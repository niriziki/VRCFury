using UnityEngine;
using VF.Component;
using VF.Feature.Base;
using VF.Injector;
using VF.Service;
using VF.Utils.Controller;

namespace VF.Plugin {
    /**
     * Upstream gives a plug its "SPS Enabled" parameter only once something in the build
     * animates the plug's enabled state. Animations SPS-NDMF cannot see during the build (the
     * avatar's own controllers and MA Merge Animators, rewritten after Modular Avatar by
     * SpsExternalAnimationRewritePass) need that parameter to already be in the controller
     * SPS hands over, so every deforming plug gets it here.
     *
     * Upstream creates the parameter from inside its clip rewrite, so the rewrite is run on a
     * throwaway clip that animates the plug's enabled state.
     */
    [VFService]
    internal class SpsPlugEnabledParameterService {
        [VFAutowired] private readonly BakeHapticPlugsService bake;

        [FeatureBuilderAction(FeatureOrder.HapticsAnimationRewrites, -1)]
        public void Apply() {
            foreach (var rewrite in bake.GetSpsRewrites()) {
                var clip = VFClip.Create();
                clip.SetCurve(rewrite.plugObject, typeof(VRCFuryHapticPlug), "spsAnimatedEnabled",
                    AnimationCurve.Constant(0, 0, 1));
                bake.RewriteClipForSps(clip, rewrite);
            }
        }
    }
}
