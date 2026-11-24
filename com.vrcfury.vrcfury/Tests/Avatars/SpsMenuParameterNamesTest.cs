using System.Linq;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VF.Plugin;
using VRC.Core;

namespace VF.Tests {
    /// <summary>
    /// The menu toggles the build generates are found again by parameter name, so the names
    /// SpsMenuParameterNames predicts have to be the ones the build really uses.
    /// </summary>
    [Category("VRCFury")]
    public class SpsMenuParameterNamesTest {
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

        // An avatar that was never uploaded has no blueprint ID.
        [TestCase("")]
        [TestCase("avtr_00000000-0000-0000-0000-000000000000")]
        public void BuiltNamesMatchTheRule(string blueprintId) {
            var pipeline = avatar.GetComponent<PipelineManager>();
            if (pipeline == null) pipeline = avatar.AddComponent<PipelineManager>();
            pipeline.blueprintId = blueprintId;

            var socketObject = new GameObject("SocketA");
            socketObject.transform.SetParent(avatar.transform, false);
            socketObject.transform.localPosition = new Vector3(0, 1f, 0.1f);
            socketObject.AddComponent<VRCFuryHapticSocket>();
            var socketName = SpsMenuParameterNames.ForSocket(blueprintId, avatar, socketObject);

            var errors = SpsBuildTestUtil.Build(avatar);
            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error), Is.Empty,
                "the build reported an error");

            Assert.That(SpsBuildTestUtil.FindToggles(avatar, socketName), Has.Count.EqualTo(1));
            Assert.That(SpsBuildTestUtil.FindToggles(avatar, SpsMenuParameterNames.ForAuto(blueprintId)),
                Has.Count.EqualTo(1));
            Assert.That(SpsBuildTestUtil.FindToggles(avatar, SpsMenuParameterNames.ForLegacySupport(blueprintId)),
                Has.Count.EqualTo(1));
        }
    }
}
