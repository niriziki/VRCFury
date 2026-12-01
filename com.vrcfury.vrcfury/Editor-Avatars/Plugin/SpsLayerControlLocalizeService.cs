using System;
using System.Collections.Generic;
using System.Linq;
using VF.Feature.Base;
using VF.Injector;
using VF.Service;
using VF.Utils;
using VF.Utils.Controller;
using VRC.SDK3.Avatars.Components;

namespace VF.Plugin {
    /**
     * FixMasksService copies a Gesture layer into FX, and the Gesture layer's controls of its own
     * weight then also point at the copy in FX. Modular Avatar merges each SPS controller on its own
     * and renumbers only the controls pointing into the same controller, so one pointing from Gesture
     * into FX keeps its index and lands on whatever layer of the avatar's FX has it. Each such control
     * moves to the matching state of the copy, where it points into its own controller.
     */
    [VFService]
    internal class SpsLayerControlLocalizeService {
        [VFAutowired] private readonly ControllersService controllers;

        [FeatureBuilderAction(FeatureOrder.AnimatorLayerControlFix, 1)]
        public void Apply() {
            var all = controllers.GetAllUsedControllers();
            foreach (var controller in all) {
                var typeName = VRCFEnumUtils.GetName(controller.GetType());
                foreach (var layer in controller.GetLayers()) {
                    foreach (var (key, container) in Containers(layer)) {
                        foreach (var behaviour in container.ToArray()) {
                            var control = behaviour.Read<VRCAnimatorLayerControl>();
                            if (control == null) continue;
                            var targetName = VRCFEnumUtils.GetName(control.playable);
                            if (targetName == typeName) continue;
                            var targetLayer = all
                                .FirstOrDefault(c => VRCFEnumUtils.GetName(c.GetType()) == targetName)
                                ?.GetLayer(control.layer);
                            var matches = targetLayer == null
                                ? Array.Empty<VFBehaviourContainer>()
                                : Containers(targetLayer).Where(t => t.key.Equals(key)).Select(t => t.container).ToArray();
                            if (matches.Length != 1) {
                                throw new Exception(
                                    $"{layer.prettyName} controls {targetName} layer {control.layer}, which has no state matching `{key.state ?? key.path}`");
                            }
                            container.Remove(behaviour);
                            matches[0].Add(behaviour);
                        }
                    }
                }
            }
        }

        private static IEnumerable<((string path, string state) key, VFBehaviourContainer container)> Containers(VFLayer layer) {
            var paths = new Dictionary<VFStateMachine, string>();
            foreach (var stateMachine in layer.allStateMachines) {
                if (!paths.ContainsKey(stateMachine)) paths[stateMachine] = "";
                // Visited parent first, so the last write for each child comes from its own parent.
                foreach (var child in stateMachine.GetAllStateMachines().Skip(1)) {
                    paths[child] = paths[stateMachine] + "/" + child.name;
                }
            }
            foreach (var stateMachine in layer.allStateMachines) {
                yield return ((paths[stateMachine], null), stateMachine.behaviours);
                foreach (var state in stateMachine.states) {
                    yield return ((paths[stateMachine], state.name), state.behaviours);
                }
            }
        }
    }
}
