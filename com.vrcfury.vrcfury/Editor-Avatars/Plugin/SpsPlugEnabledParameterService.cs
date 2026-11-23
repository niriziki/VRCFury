using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VF.Component;
using VF.Feature.Base;
using VF.Injector;
using VF.Service;
using VF.Utils;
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
        [VFAutowired] private readonly ExpressionParamsService expressionParams;

        private readonly HashSet<string> parameters = new HashSet<string>();

        [FeatureBuilderAction(FeatureOrder.HapticsAnimationRewrites, -1)]
        public void Create() {
            foreach (var rewrite in bake.GetSpsRewrites()) {
                var clip = VFClip.Create();
                clip.SetCurve(rewrite.plugObject, typeof(VRCFuryHapticPlug), "spsAnimatedEnabled",
                    AnimationCurve.Constant(0, 0, 1));
                bake.RewriteClipForSps(clip, rewrite);
                parameters.UnionWith(clip.GetFloatBindings()
                    .Where(binding => binding.GetPropType() == EditorCurveBindingType.Aap)
                    .Select(binding => binding.propertyName));
            }
        }

        /**
         * With nothing in this build writing to them, TreeFlatteningService takes the parameters
         * for constants and folds them out of the trees that read them. Expression parameters
         * are exempt, so list them as such for as long as it runs.
         */
        [FeatureBuilderAction(FeatureOrder.TreeFlattening, -1)]
        public void BeforeTreeFlattening() {
            foreach (var name in parameters) {
                expressionParams.AddOrMerge(ExpressionParam.Create(name).Float().Unsynced());
            }
        }

        [FeatureBuilderAction(FeatureOrder.TreeFlattening, 1)]
        public void AfterTreeFlattening() {
            if (parameters.Count == 0) return;
            expressionParams.SetParameters(expressionParams.Where(p => !parameters.Contains(p.name)).ToArray());
        }
    }
}
