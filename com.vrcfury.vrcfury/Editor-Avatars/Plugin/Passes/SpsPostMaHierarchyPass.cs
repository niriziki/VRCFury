using System;
using nadena.dev.ndmf;
using VF.Builder.Haptics;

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

            spsCtx.Injector.GetService<SpsSelfRequestedFeaturesService>().ApplyShowInFirstPerson();
        }
    }
}
