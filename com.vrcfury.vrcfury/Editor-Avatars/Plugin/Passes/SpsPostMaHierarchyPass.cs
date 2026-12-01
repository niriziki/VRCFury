using nadena.dev.ndmf;

namespace VF.Plugin.Passes {
    /// <summary>
    /// Upstream VRCFury runs after Modular Avatar, so its checks that depend on where an object
    /// sits in the hierarchy see the objects MA has moved (Bone Proxy, Merge Armature, Replace
    /// Object) at their final place. SPS runs before MA, so those checks run here instead.
    /// </summary>
    internal class SpsPostMaHierarchyPass : Pass<SpsPostMaHierarchyPass> {
        public override string DisplayName => "SPS Post-MA Hierarchy";

        protected override void Execute(BuildContext context) {
            var injector = context.GetState<SpsContext>().Injector;
            if (injector == null) return;

            injector.GetService<SpsSelfRequestedFeaturesService>().ApplyShowInFirstPerson();
        }
    }
}
