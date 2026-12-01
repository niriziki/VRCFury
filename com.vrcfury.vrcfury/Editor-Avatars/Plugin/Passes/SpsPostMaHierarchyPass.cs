using System;
using System.Linq;
using nadena.dev.ndmf;
using UnityEngine;
using VF.Builder.Haptics;
using VF.Utils;

namespace VF.Plugin.Passes {
    /// <summary>
    /// Upstream VRCFury runs after Modular Avatar, so its checks that depend on where an object
    /// sits in the hierarchy see the objects MA has moved (Bone Proxy, Merge Armature, Replace
    /// Object) at their final place. SPS runs before MA, so those checks run here instead.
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
