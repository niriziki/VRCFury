using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using VF.Component;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of an avatar where SPS puts two kinds of layers
    /// into the Action controller: the one-shot init layer of a deforming plug and the layer
    /// keeping menu-toggled sockets exclusive. The avatar's own Action layers idle in a
    /// full-body pose and rely on the Action playable staying off until an emote turns it on,
    /// so nothing SPS adds may turn it on at startup.
    /// </summary>
    [Category("VRCFury")]
    public class SpsActionLayerBuildTest {
        private GameObject avatar;
        private Mesh plugMesh;
        private Material plugMat;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            plugMesh = Object.Instantiate(tmp.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(tmp);
            plugMat = new Material(Shader.Find("Standard"));
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
            if (plugMesh != null) Object.DestroyImmediate(plugMesh);
            if (plugMat != null) Object.DestroyImmediate(plugMat);
        }

        private T AddChild<T>(string name) where T : UnityEngine.Component {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform, false);
            obj.transform.localPosition = new Vector3(0, 1f, 0.2f);
            return obj.AddComponent<T>();
        }

        [Test]
        public void DeformingPlugWithExclusiveSocketsLeavesTheActionPlayableOff() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            var smr = AddChild<SkinnedMeshRenderer>("TestPlug");
            smr.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            smr.sharedMesh = plugMesh;
            smr.sharedMaterials = new[] { plugMat };
            smr.gameObject.AddComponent<VRCFuryHapticPlug>();
            AddChild<VRCFuryHapticSocket>("SocketA");
            AddChild<VRCFuryHapticSocket>("SocketB");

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
            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error), Is.Empty,
                "the build reported an error");

            var action = avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.Action)
                .Select(l => l.animatorController)
                .FirstOrDefault(c => c != null) as AnimatorController;
            Assert.That(action, Is.Not.Null, "no Action controller after build");

            // Both SPS layers have to be there, or the check below passes on an avatar that
            // never had the two of them in Action.
            var initialStates = action.layers
                .Select(l => l.stateMachine.defaultState)
                .Where(s => s != null)
                .ToArray();
            Assert.That(
                initialStates.Any(s => s.behaviours.OfType<VRCAvatarParameterDriver>()
                    .Any(d => d.parameters.Any(p => p.type == VRC_AvatarParameterDriver.ChangeType.Random))),
                Is.True, "the plug's player ID is no longer generated at startup");
            Assert.That(action.layers.Any(l => l.name.Contains("Socket Exclusivity")),
                Is.True, "the sockets are no longer kept exclusive");

            var turnsActionOn = action.layers
                .Where(l => l.stateMachine.defaultState != null)
                .Where(l => l.stateMachine.defaultState.behaviours.OfType<VRCPlayableLayerControl>()
                    .Any(c => c.layer == VRC_PlayableLayerControl.BlendableLayer.Action && c.goalWeight > 0))
                .Select(l => l.name)
                .ToArray();
            Assert.That(turnsActionOn, Is.Empty,
                "a layer turns the Action playable on as soon as the avatar loads");
        }
    }
}
