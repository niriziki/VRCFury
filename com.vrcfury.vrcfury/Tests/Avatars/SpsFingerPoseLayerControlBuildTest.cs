using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of an avatar whose socket action plays a clip with
    /// both a finger pose and an object toggle. SPS puts the finger pose into a Gesture layer that
    /// switches its own weight, and a copy of that layer into FX. Every layer control has to end up
    /// pointing at an SPS layer, never at one of the avatar's own.
    /// </summary>
    [Category("VRCFury")]
    public class SpsFingerPoseLayerControlBuildTest {
        private const string AvatarFxPrefix = "AvatarFx";
        private const string AvatarGesturePrefix = "AvatarGesture";
        private GameObject avatar;
        private GameObject toggled;
        private readonly List<Object> created = new List<Object>();

        private struct Control {
            public VRCAvatarDescriptor.AnimLayerType from;
            public int fromLayer;
            public string state;
            public VRCAnimatorLayerControl control;
        }

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
            toggled = new GameObject("Toggled");
            toggled.transform.SetParent(avatar.transform, false);
            toggled.SetActive(false);
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
            foreach (var o in created) {
                if (o != null) Object.DestroyImmediate(o);
            }
            created.Clear();
        }

        private AnimatorController NewController(string prefix, int layerCount) {
            var controller = new AnimatorController { name = prefix };
            created.Add(controller);
            for (var i = 0; i < layerCount; i++) {
                var obj = new GameObject($"{prefix}Obj{i}");
                obj.transform.SetParent(avatar.transform, false);
                var clip = new AnimationClip { name = $"{prefix}{i}On" };
                clip.SetCurve(obj.name, typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0, 1, 1));
                created.Add(clip);
                controller.AddLayer($"{prefix}{i}");
                var layers = controller.layers;
                layers[i].defaultWeight = 1;
                var state = layers[i].stateMachine.AddState("On");
                state.motion = clip;
                state.writeDefaultValues = false;
                controller.layers = layers;
            }
            return controller;
        }

        private void GiveAvatarControllers() {
            var fx = NewController(AvatarFxPrefix, 5);
            var gesture = NewController(AvatarGesturePrefix, 3);
            var descriptor = avatar.GetComponent<VRCAvatarDescriptor>();
            descriptor.customizeAnimationLayers = true;
            descriptor.baseAnimationLayers = new[] {
                VRCAvatarDescriptor.AnimLayerType.Base, VRCAvatarDescriptor.AnimLayerType.Additive,
                VRCAvatarDescriptor.AnimLayerType.Gesture, VRCAvatarDescriptor.AnimLayerType.Action,
                VRCAvatarDescriptor.AnimLayerType.FX
            }.Select(type => new VRCAvatarDescriptor.CustomAnimLayer {
                type = type,
                isDefault = type != VRCAvatarDescriptor.AnimLayerType.FX && type != VRCAvatarDescriptor.AnimLayerType.Gesture,
                animatorController = type == VRCAvatarDescriptor.AnimLayerType.FX ? fx
                    : type == VRCAvatarDescriptor.AnimLayerType.Gesture ? gesture : null
            }).ToArray();
            descriptor.specialAnimationLayers = Array.Empty<VRCAvatarDescriptor.CustomAnimLayer>();
        }

        private void AddSocketWithFingerPoseClip() {
            AddSocketWithClip("TestSocket", NewFingerPoseClip());
        }

        private AnimationClip NewFingerPoseClip() {
            var clip = new AnimationClip { name = "FingerPose" };
            clip.SetCurve("", typeof(Animator), "LeftHand.Index.1 Stretched", AnimationCurve.Constant(0, 1, -1));
            clip.SetCurve("Toggled", typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0, 1, 1));
            created.Add(clip);
            return clip;
        }

        private void AddSocketWithClip(string name, AnimationClip clip) {
            var socketObj = new GameObject(name);
            socketObj.transform.SetParent(avatar.transform, false);
            socketObj.transform.localPosition = new Vector3(0, 1f, 0.2f);
            socketObj.AddComponent<VRCFuryHapticSocket>().activeActions = new State {
                actions = { new AnimationClipAction { motion = clip } }
            };
        }

        private Dictionary<VRCAvatarDescriptor.AnimLayerType, AnimatorController> Build() {
            var processorType = typeof(BuildContext).Assembly.GetType("nadena.dev.ndmf.AvatarProcessor");
            var process = processorType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(m => {
                    var ps = m.GetParameters();
                    return m.Name == "ProcessAvatar" && ps.Length == 2
                        && ps[0].ParameterType == typeof(GameObject) && ps[1].ParameterType == typeof(BuildPhase);
                });
            var errors = ErrorReport.CaptureErrors(
                () => process.Invoke(null, new object[] { avatar, BuildPhase.Transforming }));
            var bad = errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error).ToArray();
            Assert.That(bad, Is.Empty,
                "the build reported an error: " + string.Join("; ", bad.Select(e => e.TheError.ToMessage())));

            return avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Where(l => l.animatorController is AnimatorController)
                .ToDictionary(l => l.type, l => (AnimatorController)l.animatorController);
        }

        private static IEnumerable<(string state, StateMachineBehaviour[] behaviours)> AllBehaviours(AnimatorStateMachine sm) {
            yield return (sm.name, sm.behaviours);
            foreach (var child in sm.states) yield return (child.state.name, child.state.behaviours);
            foreach (var child in sm.stateMachines) {
                foreach (var b in AllBehaviours(child.stateMachine)) yield return b;
            }
        }

        private static List<Control> AllControls(Dictionary<VRCAvatarDescriptor.AnimLayerType, AnimatorController> controllers) {
            return controllers.SelectMany(kvp => kvp.Value.layers.SelectMany((layer, i) =>
                AllBehaviours(layer.stateMachine).SelectMany(s => s.behaviours.OfType<VRCAnimatorLayerControl>()
                    .Select(c => new Control { from = kvp.Key, fromLayer = i, state = s.state, control = c }))))
                .ToList();
        }

        private static string TargetName(Dictionary<VRCAvatarDescriptor.AnimLayerType, AnimatorController> controllers, VRCAnimatorLayerControl c) {
            var type = (VRCAvatarDescriptor.AnimLayerType)Enum.Parse(typeof(VRCAvatarDescriptor.AnimLayerType), c.playable.ToString());
            if (!controllers.TryGetValue(type, out var target)) return "(no controller)";
            if (c.layer < 0 || c.layer >= target.layers.Length) return "(out of range)";
            return target.layers[c.layer].name;
        }

        private static string Describe(Dictionary<VRCAvatarDescriptor.AnimLayerType, AnimatorController> controllers) {
            var lines = new List<string>();
            foreach (var type in new[] { VRCAvatarDescriptor.AnimLayerType.FX, VRCAvatarDescriptor.AnimLayerType.Gesture }) {
                if (!controllers.TryGetValue(type, out var c)) continue;
                lines.Add($"{type}: " + string.Join(", ", c.layers.Select((l, i) => $"{i}={l.name}")));
            }
            foreach (var c in AllControls(controllers)) {
                lines.Add($"{c.from}[{c.fromLayer}] '{c.state}' goal {c.control.goalWeight} -> {c.control.playable}[{c.control.layer}] {TargetName(controllers, c.control)}");
            }
            return string.Join("\n", lines);
        }

        [Test]
        public void LayerControlsOnlyReachTheLayersSpsAdded() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            GiveAvatarControllers();
            AddSocketWithFingerPoseClip();
            AssertLayerControls(1);
        }

        [Test]
        public void TwoActionsPlayingTheSameClipEachGetTheirOwnControls() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            GiveAvatarControllers();
            var clip = NewFingerPoseClip();
            AddSocketWithClip("TestSocket1", clip);
            AddSocketWithClip("TestSocket2", clip);
            AssertLayerControls(2);
        }

        private void AssertLayerControls(int actionCount) {
            var controllers = Build();
            var report = Describe(controllers);

            // Modular Avatar's MMD layers switch the avatar's own layers on purpose.
            var controls = AllControls(controllers)
                .Where(c => !controllers[c.from].layers[c.fromLayer].name.StartsWith("Modular Avatar:"))
                .ToList();
            Assert.That(controls, Is.Not.Empty, "no layer controls at all, so the finger pose layer is missing:\n" + report);

            var notSps = controls.Where(c => !TargetName(controllers, c.control).StartsWith("[VF")).ToArray();
            Assert.That(notSps, Is.Empty, "a layer control reaches a layer SPS did not add:\n" + report);

            var crossController = controls.Where(c => c.from.ToString() != c.control.playable.ToString()).ToArray();
            Assert.That(crossController, Is.Empty, "a layer control still reaches into another controller:\n" + report);

            foreach (var type in new[] { VRCAvatarDescriptor.AnimLayerType.FX, VRCAvatarDescriptor.AnimLayerType.Gesture }) {
                var layers = controllers[type].layers;
                var handIndex = Array.FindIndex(layers, l => l.name.Contains("Left Hand"));
                Assert.That(handIndex, Is.Not.EqualTo(-1), $"no hand layer in {type}:\n" + report);
                var own = controls.Where(c => c.from == type && c.fromLayer == handIndex).ToArray();
                Assert.That(own.Select(c => c.control.layer).Distinct(), Is.EqualTo(new[] { handIndex }),
                    $"the hand layer in {type} does not switch its own weight:\n" + report);
                Assert.That(own.Select(c => c.control.goalWeight).OrderBy(w => w),
                    Is.EqualTo(Enumerable.Repeat(0f, actionCount).Concat(Enumerable.Repeat(1f, actionCount))),
                    $"the hand layer in {type} does not turn itself both on and off:\n" + report);

                var handStates = AllBehaviours(layers[handIndex].stateMachine).ToArray();
                foreach (var (stateName, goal) in new[] { ("FingerPose", 1f), ("FingerPose - Out", 0f) }) {
                    // A later copy of a name gets a numeric suffix (FingerPose_2).
                    var perState = handStates.Where(s => System.Text.RegularExpressions.Regex.IsMatch(s.state, $"^{stateName}(_\\d+)?$"))
                        .Select(s => s.behaviours.OfType<VRCAnimatorLayerControl>().Count(c => c.goalWeight == goal))
                        .ToArray();
                    Assert.That(perState, Is.EqualTo(Enumerable.Repeat(1, actionCount)),
                        $"each '{stateName}' state in the hand layer of {type} needs exactly one control with goal {goal}, got [{string.Join(",", perState)}] among states [{string.Join(" | ", handStates.Select(s => s.state))}]:\n" + report);
                }
            }

            var fxHand = controllers[VRCAvatarDescriptor.AnimLayerType.FX].layers.First(l => l.name.Contains("Left Hand"));
            var togglesObject = fxHand.stateMachine.states
                .Select(s => s.state.motion).OfType<AnimationClip>()
                .SelectMany(UnityEditor.AnimationUtility.GetCurveBindings)
                .Any(b => b.path == "Toggled" && b.propertyName == "m_IsActive");
            Assert.That(togglesObject, Is.True, "the FX copy of the hand layer does not toggle the object:\n" + report);

            // The copy only switches its weight if it follows the same transitions as the Gesture layer.
            var fxParams = controllers[VRCAvatarDescriptor.AnimLayerType.FX].parameters.Select(p => p.name).ToArray();
            var conditions = fxHand.stateMachine.entryTransitions.SelectMany(t => t.conditions)
                .Concat(fxHand.stateMachine.states.SelectMany(s => s.state.transitions).SelectMany(t => t.conditions))
                .Select(c => c.parameter)
                .ToArray();
            Assert.That(conditions, Is.Not.Empty, "the FX copy of the hand layer has no transitions:\n" + report);
            Assert.That(conditions.Except(fxParams), Is.Empty,
                "the FX copy of the hand layer waits on a parameter FX does not have:\n" + report);
        }
    }
}
