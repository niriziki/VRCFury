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
                    var sources = Containers(layer).ToArray();
                    for (var i = 0; i < sources.Length; i++) {
                        var (key, container) = sources[i];
                        // The copy keeps the order of the original, so the k-th state with a name is the k-th of the copy.
                        var occurrence = sources.Take(i).Count(s => s.key.Equals(key));
                        foreach (var behaviour in container.ToArray()) {
                            var control = behaviour.Read<VRCAnimatorLayerControl>();
                            if (control == null) continue;
                            var targetName = VRCFEnumUtils.GetName(control.playable);
                            if (targetName == typeName) continue;
                            var targetLayer = all
                                .FirstOrDefault(c => VRCFEnumUtils.GetName(c.GetType()) == targetName)
                                ?.GetLayer(control.layer);
                            var candidates = targetLayer == null
                                ? new List<VFBehaviourContainer>()
                                : Containers(targetLayer).Where(t => t.key.Equals(key)).Select(t => t.container).ToList();
                            var match = candidates.ElementAtOrDefault(occurrence);
                            if (match == null || candidates.Count != sources.Count(s => s.key.Equals(key))) {
                                throw new Exception(
                                    $"{layer.prettyName} controls {targetName} layer {control.layer}, which does not have the same states matching `{key.state ?? key.path}`");
                            }
                            container.Remove(behaviour);
                            match.Add(behaviour);
                        }
                    }
                }
            }
        }

        private static IEnumerable<VFStateMachine> DirectChildren(VFStateMachine stateMachine) {
            var descendants = stateMachine.GetAllStateMachines().Skip(1).ToList();
            var nested = new HashSet<VFStateMachine>(descendants.SelectMany(d => d.GetAllStateMachines().Skip(1)));
            return descendants.Where(d => !nested.Contains(d));
        }

        private static void AssignPaths(VFStateMachine stateMachine, string path, Dictionary<VFStateMachine, string> paths) {
            paths[stateMachine] = path;
            foreach (var child in DirectChildren(stateMachine)) {
                AssignPaths(child, path + "/" + child.name, paths);
            }
        }

        private static IEnumerable<((string path, string state) key, VFBehaviourContainer container)> Containers(VFLayer layer) {
            var paths = new Dictionary<VFStateMachine, string>();
            var root = layer.allStateMachines.FirstOrDefault();
            if (root != null) AssignPaths(root, "", paths);
            foreach (var stateMachine in layer.allStateMachines) {
                yield return ((paths[stateMachine], null), stateMachine.behaviours);
                foreach (var state in stateMachine.states) {
                    yield return ((paths[stateMachine], state.name), state.behaviours);
                }
            }
        }
    }
}
