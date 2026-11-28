using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VF.Component;
using VRC.SDK3.Avatars.Components;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build of plugs and sockets whose parents are switched on and off by animations
    /// SPS cannot see during its own build (delivered here via MA Merge Animator), verifying
    /// that the enabled state SPS tracks for them follows those animations in the merged FX.
    /// </summary>
    [Category("VRCFury")]
    public class SpsExternalObjectToggleBuildTest {
        private GameObject avatar;
        private readonly List<Object> assets = new List<Object>();

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
            foreach (var asset in assets) if (asset != null) Object.DestroyImmediate(asset);
            assets.Clear();
        }

        private T Track<T>(T asset) where T : Object {
            assets.Add(asset);
            return asset;
        }

        private GameObject NewChild(string name, bool active) {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform, false);
            obj.SetActive(active);
            return obj;
        }

        private SkinnedMeshRenderer AddPlug(GameObject parent) {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            var mesh = Track(Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh));
            Object.DestroyImmediate(tmp);

            var plugObj = new GameObject("TestPlug");
            plugObj.transform.SetParent(parent.transform, false);
            plugObj.transform.localPosition = new Vector3(0, 1f, 0.2f);
            plugObj.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            var smr = plugObj.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterials = new[] { Track(new Material(Shader.Find("Standard"))) };
            plugObj.AddComponent<VRCFuryHapticPlug>();
            return smr;
        }

        /**
         * A float parameter blending between a clip that turns the object off (at 0) and one
         * that turns it on (at 1).
         */
        private void AddExternalToggle(string path, string parameter) {
            AnimationClip Clip(string name, float active) {
                var clip = Track(new AnimationClip { name = name });
                clip.SetCurve(path, typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0, 0, active));
                return clip;
            }
            var tree = Track(new BlendTree {
                name = "ExternalToggle",
                blendType = BlendTreeType.Simple1D,
                blendParameter = parameter,
                useAutomaticThresholds = false
            });
            tree.AddChild(Clip("ExternalToggleOff", 0), 0);
            tree.AddChild(Clip("ExternalToggleOn", 1), 1);

            var controller = Track(new AnimatorController { name = "ExternalToggleController" });
            controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
            controller.AddLayer("ExternalToggle");
            controller.layers[0].stateMachine.AddState("Toggle").motion = tree;

            var merge = NewChild("ExternalToggleMA", true).AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = controller;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
        }

        private AnimatorController Build() {
            var errors = SpsBuildTestUtil.Build(avatar);
            Assert.That(
                errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error).Select(e => e.TheError.ToMessage()),
                Is.Empty, "the build reported an error");
            var fx = avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX)
                .Select(l => l.animatorController)
                .FirstOrDefault(c => c != null);
            Assert.That(fx, Is.Not.Null, "no FX controller after build");
            return (AnimatorController)fx;
        }

        /**
         * The values the clip gives to the parameters mirroring "this object is on", as the
         * difference from the state the object was built in.
         */
        private static float[] SelfDeltas(AnimatorController fx, string clipName) {
            var clip = fx.animationClips.Where(c => c != null).Distinct()
                .FirstOrDefault(c => c.name.Contains(clipName));
            Assert.That(clip, Is.Not.Null, $"{clipName} is missing from the merged FX");
            var parameters = fx.parameters.Select(p => p.name).ToArray();
            return AnimationUtility.GetCurveBindings(clip)
                .Where(b => b.path == "" && b.type == typeof(Animator) && b.propertyName.Contains("SelfDelta"))
                .Where(b => parameters.Contains(b.propertyName))
                .Select(b => AnimationUtility.GetEditorCurve(clip, b).keys[0].value)
                .ToArray();
        }

        /**
         * Plays the merged FX and reads what it writes to the plug's material for each value
         * of the parameter, in order.
         */
        private void AssertObjectEnabled(
            Renderer renderer, AnimatorController fx, string parameter, params (float value, float expected)[] steps
        ) {
            var animator = avatar.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var graph = PlayableGraph.Create("Object enabled");
            try {
                var playable = AnimatorControllerPlayable.Create(graph, fx);
                AnimationPlayableOutput.Create(graph, "FX", animator).SetSourcePlayable(playable);
                graph.Play();
                var block = new MaterialPropertyBlock();
                foreach (var (value, expected) in steps) {
                    if (parameter != null) playable.SetFloat(parameter, value);
                    for (var frame = 0; frame < 10; frame++) graph.Evaluate(1f / 60);
                    renderer.GetPropertyBlock(block);
                    Assert.That(block.GetFloat("_SPS_ObjectEnabled"), Is.EqualTo(expected),
                        $"_SPS_ObjectEnabled with {parameter} = {value}");
                }
            } finally {
                graph.Destroy();
            }
        }

        [Test]
        public void PlugUnderAnInactiveParentDeformsOnceAnExternalClipTurnsTheParentOn() {
            var renderer = AddPlug(NewChild("Toy", false));
            AddExternalToggle("Toy", "ToyOn");

            var fx = Build();

            Assert.That(SelfDeltas(fx, "ExternalToggleOn"), Is.EqualTo(new[] { 1f }));
            Assert.That(SelfDeltas(fx, "ExternalToggleOff"), Is.EqualTo(new[] { 0f }));
            AssertObjectEnabled(renderer, fx, "ToyOn", (1, 1), (0, 0), (1, 1));
        }

        [Test]
        public void ExternalToggleIsFoundAfterBoneProxyMovesTheParent() {
            var toy = NewChild("Toy", false);
            var proxy = toy.AddComponent<ModularAvatarBoneProxy>();
            proxy.boneReference = HumanBodyBones.Hips;
            proxy.attachmentMode = BoneProxyAttachmentMode.AsChildAtRoot;
            var renderer = AddPlug(toy);
            AddExternalToggle("Toy", "ToyOn");

            var fx = Build();

            Assert.That(SelfDeltas(fx, "ExternalToggleOn"), Is.EqualTo(new[] { 1f }));
            AssertObjectEnabled(renderer, fx, "ToyOn", (1, 1), (0, 0));
        }

        [Test]
        public void PlugUnderAnActiveParentStopsDeformingOnceAnExternalClipTurnsTheParentOff() {
            var renderer = AddPlug(NewChild("Toy", true));
            AddExternalToggle("Toy", "ToyOn");

            var fx = Build();

            Assert.That(SelfDeltas(fx, "ExternalToggleOn"), Is.EqualTo(new[] { 0f }));
            Assert.That(SelfDeltas(fx, "ExternalToggleOff"), Is.EqualTo(new[] { -1f }));
            AssertObjectEnabled(renderer, fx, "ToyOn", (1, 1), (0, 0), (1, 1));
        }

        [Test]
        public void PlugWithoutExternalTogglesStaysEnabled() {
            var renderer = AddPlug(NewChild("Toy", true));

            var fx = Build();

            AssertObjectEnabled(renderer, fx, null, (0, 1));
        }

        [Test]
        public void SocketUnderAnInactiveParentGetsTheExternalToggleToo() {
            var socketObj = new GameObject("TestSocket");
            socketObj.transform.SetParent(NewChild("Holder", false).transform, false);
            var socket = socketObj.AddComponent<VRCFuryHapticSocket>();
            // A socket only tracks its enabled state once something measures the plug in it.
            socket.enablePlugLengthParameter = true;
            socket.plugLengthParameterName = "TestPlugLength";
            AddExternalToggle("Holder", "HolderOn");

            var fx = Build();

            Assert.That(SelfDeltas(fx, "ExternalToggleOn"), Is.EqualTo(new[] { 1f }));
            Assert.That(SelfDeltas(fx, "ExternalToggleOff"), Is.EqualTo(new[] { 0f }));
        }
    }
}
