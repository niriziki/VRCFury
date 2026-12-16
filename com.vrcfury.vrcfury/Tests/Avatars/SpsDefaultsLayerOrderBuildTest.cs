using System;
using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of an avatar whose own FX animates the same
    /// property as an SPS action. Upstream keeps the layer holding SPS's recorded defaults at the
    /// bottom of FX, so the avatar's own layers still win over it.
    /// </summary>
    [Category("VRCFury")]
    public class SpsDefaultsLayerOrderBuildTest {
        private const string AvatarLayerName = "AvatarToggle";
        private GameObject avatar;
        private GameObject toggled;
        private AnimationClip avatarClip;
        private AnimatorController avatarFx;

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
            if (avatarClip != null) Object.DestroyImmediate(avatarClip);
            if (avatarFx != null) Object.DestroyImmediate(avatarFx);
        }

        private void GiveAvatarFx(float firstLayerWeight) {
            avatarClip = new AnimationClip { name = "AvatarToggleOn" };
            avatarClip.SetCurve("Toggled", typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0, 1, 1));
            avatarFx = new AnimatorController { name = "AvatarFx" };
            avatarFx.AddLayer(AvatarLayerName);
            var layers = avatarFx.layers;
            layers[0].defaultWeight = firstLayerWeight;
            var state = layers[0].stateMachine.AddState("On");
            state.motion = avatarClip;
            state.writeDefaultValues = false;
            avatarFx.layers = layers;

            var descriptor = avatar.GetComponent<VRCAvatarDescriptor>();
            descriptor.customizeAnimationLayers = true;
            descriptor.baseAnimationLayers = new[] {
                VRCAvatarDescriptor.AnimLayerType.Base, VRCAvatarDescriptor.AnimLayerType.Additive,
                VRCAvatarDescriptor.AnimLayerType.Gesture, VRCAvatarDescriptor.AnimLayerType.Action,
                VRCAvatarDescriptor.AnimLayerType.FX
            }.Select(type => new VRCAvatarDescriptor.CustomAnimLayer {
                type = type,
                isDefault = type != VRCAvatarDescriptor.AnimLayerType.FX,
                animatorController = type == VRCAvatarDescriptor.AnimLayerType.FX ? avatarFx : null
            }).ToArray();
            descriptor.specialAnimationLayers = Array.Empty<VRCAvatarDescriptor.CustomAnimLayer>();
        }

        private VRCFuryHapticSocket AddSocket() {
            var socketObj = new GameObject("TestSocket");
            socketObj.transform.SetParent(avatar.transform, false);
            socketObj.transform.localPosition = new Vector3(0, 1f, 0.2f);
            return socketObj.AddComponent<VRCFuryHapticSocket>();
        }

        private AnimatorController Build() {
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

            var fx = avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX)
                .Select(l => l.animatorController)
                .FirstOrDefault(c => c != null) as AnimatorController;
            Assert.That(fx, Is.Not.Null, "no FX controller after build");
            return fx;
        }

        private static bool IsDefaultsLayer(AnimatorControllerLayer layer) {
            return layer.name.EndsWith("] Defaults");
        }

        private (AnimatorControllerLayer[] layers, int defaultsIndex, int avatarIndex, string order) BuildWithSharedProperty(
            float avatarFirstLayerWeight
        ) {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            GiveAvatarFx(avatarFirstLayerWeight);
            AddSocket().activeActions = new State {
                actions = { new ObjectToggleAction { obj = toggled, mode = ObjectToggleAction.Mode.TurnOn } }
            };

            var layers = Build().layers;
            var order = string.Join(", ", layers.Select(l => $"{l.name} ({l.defaultWeight})"));
            var defaultsIndex = Array.FindIndex(layers, IsDefaultsLayer);
            var avatarIndex = Array.FindIndex(layers, l => l.name == AvatarLayerName);
            Assert.That(defaultsIndex, Is.Not.EqualTo(-1), "no SPS Defaults layer: " + order);
            Assert.That(avatarIndex, Is.Not.EqualTo(-1), "the avatar's own layer is missing: " + order);

            var recorded = layers[defaultsIndex].stateMachine.states
                .Select(s => s.state.motion)
                .OfType<AnimationClip>()
                .SelectMany(AnimationUtility.GetCurveBindings)
                .Any(b => b.path == "Toggled" && b.type == typeof(GameObject) && b.propertyName == "m_IsActive");
            Assert.That(recorded, Is.True,
                "the Defaults layer does not record the property the avatar also animates: " + order);
            return (layers, defaultsIndex, avatarIndex, order);
        }

        [Test]
        public void DefaultsLayerIsBelowTheAvatarsOwnLayers() {
            var (_, defaultsIndex, avatarIndex, order) = BuildWithSharedProperty(1);
            Assert.That(defaultsIndex, Is.LessThan(avatarIndex),
                "the SPS Defaults layer overrides the avatar's own layer: " + order);
        }

        [Test]
        public void AvatarsFirstLayerStillAppliesWhenPushedDown() {
            var (layers, defaultsIndex, avatarIndex, order) = BuildWithSharedProperty(0);
            Assert.That(defaultsIndex, Is.LessThan(avatarIndex),
                "the SPS Defaults layer overrides the avatar's own layer: " + order);
            Assert.That(layers[avatarIndex].defaultWeight, Is.EqualTo(1),
                "the avatar's first layer lost the full weight unity gave it at index 0: " + order);
        }

        [Test]
        public void OtherSpsLayersStayAboveTheAvatarsOwnLayers() {
            var (layers, _, avatarIndex, order) = BuildWithSharedProperty(1);
            var below = layers.Take(avatarIndex).Where(l => !l.name.StartsWith("Modular Avatar:") && !IsDefaultsLayer(l))
                .Select(l => l.name).ToArray();
            Assert.That(below, Is.Empty, "SPS layers moved below the avatar's own layer: " + order);
            Assert.That(layers.Skip(avatarIndex + 1).Any(l => l.name.StartsWith("[VF")), Is.True,
                "no SPS layer above the avatar's own layer: " + order);
            Assert.That(layers.Count(IsDefaultsLayer), Is.EqualTo(1), "the Defaults layer was merged more than once: " + order);
            Assert.That(avatar.GetComponentsInChildren<ModularAvatarMergeAnimator>(true), Is.Empty,
                "a Merge Animator was left behind");
        }
    }
}
