using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEngine;
using VF.Builder;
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
            SpsErrors.ReportUnsupportedActions(avatarObj);

            // Check if any SPS components exist
            var hasSps = avatarObj.GetComponentInChildren<VRCFuryHapticPlug>(true) != null
                      || avatarObj.GetComponentInChildren<VRCFuryHapticSocket>(true) != null;
            var spsMenusAll = avatarObj.GetComponentsInChildren<VRCFurySpsMenus>(true);
            if (!hasSps) {
                // Without any SPS content, the menu component must not leave an
                // empty submenu behind when MA resolves the menu tree.
                foreach (var spsMenus in spsMenusAll) {
                    UnityEngine.Object.DestroyImmediate(spsMenus);
                }
                return;
            }
            if (spsMenusAll.Length > 1) {
                throw new System.Exception(
                    "Multiple SPS Menus components were found on this avatar. Only one is allowed.");
            }
            if (spsMenusAll.Length == 1) {
                // Remove legacy SpsOptions containers so their menuPath cannot
                // move the menu away from the default "SPS" folder that
                // SpsOutputPass extracts (the SPS Menus component wins).
                foreach (var vf in avatarObj.GetComponentsInChildren<VF.Model.VRCFury>(true)) {
                    if (vf.content is VF.Model.Feature.SpsOptions) {
                        UnityEngine.Object.DestroyImmediate(vf);
                    }
                }
                // Carry saveSockets/legacyModeEnabledOnAvatarLoad through the
                // unmodified upstream pipeline by injecting a temporary SpsOptions
                // feature into the build clone. The menu itself is generated the
                // same way with or without this injection (menuPath defaults to
                // "SPS" either way); it only exists to deliver these two settings.
                var tmp = avatarObj.AddComponent<VF.Model.VRCFury>();
                tmp.content = new VF.Model.Feature.SpsOptions {
                    saveSockets = spsMenusAll[0].saveSockets,
                    legacyModeEnabledOnAvatarLoad = spsMenusAll[0].legacyModeEnabledOnAvatarLoad,
                };
            }

            var containerPath = AssetDatabase.GetAssetPath(context.AssetContainer);
            if (string.IsNullOrEmpty(containerPath))
                throw new System.Exception("SPS-NDMF requires NDMF AssetSaver (got null AssetContainer).");
            TmpFilePackage.TmpDirPath = Path.Combine(Path.GetDirectoryName(containerPath), "spsndmf-temp");

            var avatarVf = avatarObj.asVf();
            var output = new NdmfAvatarOutput(avatar);
            var injector = VRCFuryInjectorBuilder.CreateForNdmf(avatar, avatarVf, output);

            // Store context for SpsOutputPass
            var spsCtx = context.GetState<SpsContext>();
            spsCtx.Injector = injector;
            spsCtx.AvatarOutput = output;
            if (BuildTargetUtils.IsDesktop()) {
                spsCtx.ScaleCheckedOwners = avatarObj.GetComponentsInChildren<VRCFuryHapticPlug>(true)
                    .Where(plug => !plug.fromSpsForAll)
                    .Select(plug => (plug.gameObject, "plug"))
                    .Concat(avatarObj.GetComponentsInChildren<VRCFuryHapticSocket>(true)
                        .Where(socket => !socket.fromSpsForAll)
                        .Select(socket => (socket.gameObject, "socket")))
                    .ToList();
            }

            // Modular Avatar moves these later, and the plug has to be measured where it ends up.
            MaHierarchyResolver.AlignToBoneProxyTargets(avatarVf,
                avatarObj.GetComponentsInChildren<VRCFuryHapticPlug>(true).Select(plug => plug.owner()));

            var existingTransforms = new HashSet<Transform>(avatarObj.GetComponentsInChildren<Transform>(true));

            // Run VRCFury's full build pipeline
            try {
                VRCFuryBuilder.RunForNdmf(avatarVf, injector);
            } catch {
                // A half-built result must not reach SpsOutputPass or the passes after Modular Avatar.
                spsCtx.Injector = null;
                spsCtx.AvatarOutput = null;
                throw;
            } finally {
                // The build nulls every Animator's humanoid Avatar and only restores it at its end.
                injector.GetService<NdmfAnimatorSafetyService>().RestoreHumanoidAvatars();
            }

            SpsMaterialOriginService.RegisterCopies(avatarObj);
            SpsPhysBoneBlockerService.BlockCreatedObjects(avatarObj, existingTransforms);
            spsCtx.DeformedRenderers = CaptureDeformedRenderers(injector);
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
                var mesh = skin.GetMesh();
                result.Add((skin, bakeRoot, worldLength / bakeRoot.worldScale.x, mesh == null ? 0 : mesh.vertexCount));
            }
            return result;
        }
    }
}
