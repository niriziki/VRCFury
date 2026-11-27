using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VF.Feature.Base;
using VF.Injector;
using VF.Service;
using VF.Utils;
using VF.Utils.Controller;

namespace VF.Plugin {
    /**
     * Upstream works out whether an object is on from the clips in the build that switch it or
     * one of its parents: each such object gets a parameter, and those clips are made to drive
     * it. The clips that do the switching on an SPS-NDMF avatar (the avatar's own controllers,
     * MA Merge Animators, MA's reactive components) only become reachable after Modular Avatar,
     * so the build finds none and takes anything under an inactive parent for permanently off.
     *
     * Hand upstream a throwaway clip switching on every object it would look for, so that each
     * of them gets its parameter. SpsExternalAnimationRewritePass then makes the real clips
     * drive those parameters.
     */
    [VFService]
    internal class SpsExternalObjectTogglesService {
        [VFAutowired] private readonly VFGameObject avatarObject;
        [VFAutowired] private readonly IsObjectEnabledService objectEnabled;
        [VFAutowired] private readonly AllClipsService allClips;

        private readonly List<(VFGameObject obj, bool initiallyActive, VFClip clip)> declared =
            new List<(VFGameObject, bool, VFClip)>();

        [FeatureBuilderAction(FeatureOrder.IsObjectEnabled, -1)]
        public void Declare() {
            var tracked = typeof(IsObjectEnabledService)
                .GetField("hierarchyEnabled", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(objectEnabled) as Dictionary<VFGameObject, VFAParam>;
            if (tracked == null) {
                throw new InvalidOperationException("IsObjectEnabledService no longer keeps the objects it tracks in hierarchyEnabled");
            }

            var seen = new HashSet<VFGameObject>();
            foreach (var obj in tracked.Keys) {
                for (var current = obj; current != null && current != avatarObject && seen.Add(current); current = current.parent) {
                    var clip = VFClip.Create();
                    clip.SetEnabled(current, true);
                    allClips.AddAdditionalManagedClip(clip);
                    declared.Add((current, current.active, clip));
                }
            }
        }

        /**
         * The parameter upstream gave each object, which follows the object's own active state as
         * the difference from the state it was built in.
         */
        public IReadOnlyList<(VFGameObject obj, bool initiallyActive, string parameter)> GetToggles() {
            return declared
                .SelectMany(d => d.clip.GetFloatBindings()
                    .Where(binding => binding.GetPropType() == EditorCurveBindingType.Aap)
                    .Select(binding => (d.obj, d.initiallyActive, binding.propertyName)))
                .ToArray();
        }
    }
}
