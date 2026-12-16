using System;
using System.Linq;
using nadena.dev.ndmf;
using UnityEngine;
using VF.Builder.Haptics;
using VF.Utils;

namespace VF.Plugin.Passes {
    /// <summary>
    /// Upstream VRCFury runs after Modular Avatar, so it sees the hierarchy and renderers as MA
    /// left them (Bone Proxy, Merge Armature, Replace Object, Shape Changer). SPS runs before MA,
    /// so what depends on MA's result is done here instead: head chop registration, the scale
    /// check, extending the bounds of plug renderers, Update When Offscreen, and the check that
    /// a plug's vertex count is unchanged.
    /// </summary>
    internal class SpsPostMaHierarchyPass : Pass<SpsPostMaHierarchyPass> {
        public override string DisplayName => "SPS Post-MA Hierarchy";

        protected override void Execute(BuildContext context) {
            var spsCtx = context.GetState<SpsContext>();
            if (spsCtx.Injector == null) return;

            foreach (var (owner, type) in spsCtx.ScaleCheckedOwners) {
                if (owner == null) continue;
                using (ErrorReport.WithContextObject(owner)) {
                    try {
                        HapticUtils.AssertValidScale(owner, type);
                    } catch (Exception e) {
                        ErrorReport.ReportException(e);
                    }
                }
            }

            foreach (var (renderer, bakeRoot, localLength, vertexCount) in spsCtx.DeformedRenderers) {
                if (renderer == null) continue;
                var mesh = renderer.GetMesh();
                if (mesh != null && mesh.vertexCount != vertexCount && vertexCount > 0) {
                    SpsErrors.ReportPlugVertexCountChanged(renderer.gameObject);
                }
                if (bakeRoot == null) continue;
                SpsConfigurer.ExtendBoundsForSps(renderer, bakeRoot, localLength * bakeRoot.transform.lossyScale.x);
                if (renderer is SkinnedMeshRenderer skin
                    && !skin.sharedMaterials.Any(mat => DpsConfigurer.IsDps(mat) || TpsConfigurer.IsTps(mat))) {
                    skin.updateWhenOffscreen = false;
                }
            }

            spsCtx.Injector.GetService<SpsSelfRequestedFeaturesService>().ApplyShowInFirstPerson();
        }
    }
}
