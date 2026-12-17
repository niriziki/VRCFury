using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using VF.Builder;
using VF.Builder.Haptics;
using VF.Component;
using VF.Injector;
using VF.Inspector;
using VF.Service;
using VF.Utils;
using VRC.SDK3.Avatars.Components;

namespace VF.Plugin.Passes {
    /// <summary>
    /// Main SPS build pass. Runs VRCFury's build pipeline (ApplyFuryConfigs)
    /// with NdmfAvatarOutput so that Controller/Menu/Params are recorded
    /// instead of written to the Avatar Descriptor.
    /// GameObjects and Contacts are created directly in the hierarchy.
    /// </summary>
    internal class SpsBuildPass : Pass<SpsBuildPass> {
        public override string DisplayName => "SPS Build";

        protected override void Execute(BuildContext context) {
            var avatarObj = context.AvatarRootObject;
            if (avatarObj == null) return;

            var avatar = avatarObj.GetComponent<VRCAvatarDescriptor>();
            if (avatar == null) return;

            SpsErrors.ReportStubComponents(avatarObj);
            if (!SpsErrors.CheckDuplicateComponents(avatarObj)) return;
            foreach (var item in avatarObj.GetComponentsInChildren<VRCFurySpsSocketMenuItem>(true)) {
                if (item.GetComponent<VRCFuryHapticSocket>() == null) {
                    SpsErrors.ReportSocketMenuItemWithoutSocket(item.gameObject);
                }
            }
            SpsErrors.ReportUnsupportedActions(avatarObj);

            // Check if any SPS components exist
            var hasSps = avatarObj.GetComponentInChildren<VRCFuryHapticPlug>(true) != null
                      || avatarObj.GetComponentInChildren<VRCFuryHapticSocket>(true) != null;
            if (!hasSps) return;
            if (avatarObj.GetComponentsInChildren<VRCFurySpsMenus>(true).Length > 1) {
                throw new System.Exception(
                    "Multiple SPS Menus components were found on this avatar. Only one is allowed.");
            }

            var containerPath = AssetDatabase.GetAssetPath(context.AssetContainer);
            if (string.IsNullOrEmpty(containerPath))
                throw new System.Exception("SPS-NDMF requires NDMF AssetSaver (got null AssetContainer).");
            // Upstream compares the paths below this with asset paths, which always use forward slashes.
            TmpFilePackage.TmpDirPath = containerPath.Substring(0, containerPath.LastIndexOf('/')) + "/spsndmf-temp";

            var avatarVf = avatarObj.asVf();
            var output = new NdmfAvatarOutput(avatar);
            var injector = VRCFuryInjectorBuilder.CreateForNdmf(avatar, avatarVf, output);

            // Store context for SpsOutputPass
            var spsCtx = context.GetState<SpsContext>();
            spsCtx.Injector = injector;
            spsCtx.AvatarOutput = output;

            try {
                // Modular Avatar moves these later, and the plug has to be measured where it ends up.
                MaHierarchyResolver.AlignToBoneProxyTargets(avatarVf,
                    avatarObj.GetComponentsInChildren<VRCFuryHapticPlug>(true).Select(plug => plug.owner()));

                if (BuildTargetUtils.IsDesktop()) {
                    spsCtx.ScaleCheckedOwners = avatarObj.GetComponentsInChildren<VRCFuryHapticPlug>(true)
                        .Select(plug => plug.gameObject)
                        .Concat(avatarObj.GetComponentsInChildren<VRCFuryHapticSocket>(true)
                            .Select(socket => socket.gameObject)
                            // Upstream moves a socket whose scale is invalid here out to the avatar root.
                            .Where(HasValidScale))
                        .ToList();
                }

                var existingTransforms = new HashSet<Transform>(avatarObj.GetComponentsInChildren<Transform>(true));
                var materialsBefore = SpsMaterialOriginService.CaptureMaterials(avatarObj);

                // Run VRCFury's full build pipeline
                VRCFuryBuilder.RunForNdmf(avatarVf, injector);

                injector.GetService<SpsMaterialOriginService>().RegisterCopies(materialsBefore);
                SpsPhysBoneBlockerService.BlockCreatedObjects(avatarObj, existingTransforms);
                spsCtx.DeformedRenderers = CaptureDeformedRenderers(injector);
            } catch {
                // A half-built result must not reach SpsOutputPass or the passes after Modular Avatar.
                spsCtx.Injector = null;
                spsCtx.AvatarOutput = null;
                foreach (var item in avatarObj.GetComponentsInChildren<VRCFurySpsSocketMenuItem>(true)) item.builtControl = null;
                foreach (var item in avatarObj.GetComponentsInChildren<VRCFurySpsModeMenuItem>(true)) item.builtControl = null;
                throw;
            } finally {
                // The build nulls every Animator's humanoid Avatar and only restores it at its end.
                injector.GetService<NdmfAnimatorSafetyService>().RestoreHumanoidAvatars();
            }
        }

        private static bool HasValidScale(GameObject owner) {
            try {
                HapticUtils.AssertValidScale(owner);
                return true;
            } catch (System.Exception) {
                return false;
            }
        }

        private static readonly FieldInfo bakeResultsField = typeof(BakeHapticPlugsService)
            .GetField("bakeResults", BindingFlags.NonPublic | BindingFlags.Instance);

        private static List<(Renderer, GameObject, float, int)> CaptureDeformedRenderers(VRCFuryInjector injector) {
            if (bakeResultsField == null) {
                throw new System.Exception("BakeHapticPlugsService.bakeResults was not found");
            }
            var service = injector.GetService<BakeHapticPlugsService>();
            var bakeResults = (IDictionary<VRCFuryHapticPlug, VRCFuryHapticPlugEditor.BakeResult>)bakeResultsField.GetValue(service);
            var result = new List<(Renderer, GameObject, float, int)>();
            foreach (var rewrite in service.GetSpsRewrites()) {
                var bakeRoot = rewrite.bakeRoot;
                var skin = rewrite.skin;
                if (skin == null || bakeRoot == null) continue;
                var worldLength = bakeResults.Values.First(r => r.bakeRoot == bakeRoot).worldLength;
                result.Add((skin, bakeRoot, worldLength / bakeRoot.worldScale.x, skin.GetVertexCount()));
            }
            return result;
        }
    }
}
