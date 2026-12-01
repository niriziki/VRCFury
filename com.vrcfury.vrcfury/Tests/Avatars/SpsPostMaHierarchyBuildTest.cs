using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of sockets that Modular Avatar moves after SPS has
    /// baked them, verifying that SPS treats them by where they end up (head chop, PhysBone
    /// exclusion, scale check), as upstream does by running after MA.
    /// </summary>
    [Category("VRCFury")]
    public class SpsPostMaHierarchyBuildTest {
        private GameObject avatar;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
        }

        private Transform Bone(HumanBodyBones bone) {
            return avatar.GetComponent<Animator>().GetBoneTransform(bone);
        }

        private GameObject AddProxiedSocket(string name, Transform target) {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform, false);
            obj.AddComponent<VRCFuryHapticSocket>();
            var proxy = obj.AddComponent<ModularAvatarBoneProxy>();
            proxy.target = target;
            proxy.attachmentMode = BoneProxyAttachmentMode.AsChildAtRoot;
            return obj;
        }

        private List<ErrorContext> Build() {
            var processorType = typeof(BuildContext).Assembly.GetType("nadena.dev.ndmf.AvatarProcessor");
            var process = processorType
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(m => {
                    var ps = m.GetParameters();
                    return m.Name == "ProcessAvatar" && ps.Length == 2
                        && ps[0].ParameterType == typeof(GameObject) && ps[1].ParameterType == typeof(BuildPhase);
                });
            return ErrorReport.CaptureErrors(
                () => process.Invoke(null, new object[] { avatar, BuildPhase.Transforming }));
        }

        private static void AssertNoErrors(List<ErrorContext> errors) {
            var bad = errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error).ToArray();
            Assert.That(bad, Is.Empty, "the build reported an error: "
                + string.Join("; ", bad.Select(e => e.TheError.ToMessage())));
        }

        private static Transform BakeRoot(GameObject socket) {
            var bakeRoot = socket.transform.Find("BakedSpsSocket");
            Assert.That(bakeRoot, Is.Not.Null, "the socket was not baked");
            return bakeRoot;
        }

        private Transform[] HeadChopTargets() {
            return avatar.GetComponentsInChildren<VRCHeadChop>(true)
                .SelectMany(c => c.targetBones)
                .Select(b => b.transform)
                .Where(t => t != null)
                .ToArray();
        }

        [Test]
        public void SocketMovedUnderHeadGetsHeadChop() {
            var socket = AddProxiedSocket("ProxiedSocket", Bone(HumanBodyBones.Head));
            AssertNoErrors(Build());

            var bakeRoot = BakeRoot(socket);
            Assert.That(bakeRoot.IsChildOf(Bone(HumanBodyBones.Head)), "Modular Avatar did not move the socket");
            Assert.That(HeadChopTargets(), Has.Member(bakeRoot),
                "the bake root of a socket moved under the head is not registered for a head chop");
        }

        [Test]
        public void SocketMovedOutsideHeadGetsNoHeadChop() {
            var socket = AddProxiedSocket("ProxiedSocket", Bone(HumanBodyBones.Hips));
            AssertNoErrors(Build());

            Assert.That(HeadChopTargets(), Has.No.Member(BakeRoot(socket)));
        }

        [Test]
        public void SocketMovedUnderNonUniformScaleIsReported() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var squashed = new GameObject("Squashed").transform;
            squashed.SetParent(Bone(HumanBodyBones.Hips), false);
            squashed.localScale = new Vector3(1, 2, 1);
            AddProxiedSocket("SquashedSocket", squashed);
            var headSocket = AddProxiedSocket("HeadSocket", Bone(HumanBodyBones.Head));

            var errors = Build();

            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error)
                    .Select(e => e.TheError.ToMessage()),
                Has.Some.Contains("non-uniform scale").And.Some.Contains("SquashedSocket"),
                "a socket moved under a non-uniform scale was not reported");
            Assert.That(HeadChopTargets(), Has.Member(BakeRoot(headSocket)),
                "the rest of the pass did not run after the scale error");
        }

        private VRCPhysBone AddPhysBoneChain(out Transform middle) {
            var chain0 = new GameObject("Chain0").transform;
            chain0.SetParent(Bone(HumanBodyBones.Hips), false);
            middle = new GameObject("Chain1").transform;
            middle.SetParent(chain0, false);
            new GameObject("Chain2").transform.SetParent(middle, false);
            return chain0.gameObject.AddComponent<VRCPhysBone>();
        }

        private static bool IsIgnored(VRCPhysBone physBone, Transform obj) {
            return physBone.ignoreTransforms.Any(t => t != null && obj.IsChildOf(t));
        }

        [Test]
        public void SocketMovedIntoPhysBoneIsIgnoredByIt() {
            var physBone = AddPhysBoneChain(out var middle);
            var socket = AddProxiedSocket("ProxiedSocket", middle);
            AssertNoErrors(Build());

            var bakeRoot = BakeRoot(socket);
            Assert.That(bakeRoot.IsChildOf(middle), "Modular Avatar did not move the socket");
            Assert.That(IsIgnored(physBone, bakeRoot),
                "the PhysBone the socket was moved into does not ignore its bake root");
            Assert.That(IsIgnored(physBone, socket.transform),
                "the PhysBone the socket was moved into does not ignore the socket");
        }

        [Test]
        public void SocketWithRenderersMovedIntoPhysBoneKeepsItself() {
            var physBone = AddPhysBoneChain(out var middle);
            var socket = AddProxiedSocket("ProxiedSocket", middle);
            foreach (var name in new[] { "Mesh0", "Mesh1" }) {
                var mesh = new GameObject(name);
                mesh.transform.SetParent(socket.transform, false);
                mesh.AddComponent<MeshRenderer>();
            }
            AssertNoErrors(Build());

            Assert.That(IsIgnored(physBone, socket.transform), Is.False,
                "a socket that carries renderers was removed from the PhysBone");
            Assert.That(IsIgnored(physBone, BakeRoot(socket)),
                "the PhysBone the socket was moved into does not ignore its bake root");
        }
    }
}
