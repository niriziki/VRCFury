using System;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VF.Hooks;
using VF.Utils;
using VRC.SDK3.Dynamics.Contact.Components;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) while the VRChat SDK reports that it is publishing.
    /// Whether an avatar can be uploaded is for the SDK to decide: SPS runs before Modular Avatar
    /// and the other build tools, so the avatar it sees is not the one that is uploaded.
    /// </summary>
    [Category("VRCFury")]
    public class SpsUploadTest {
        private GameObject avatar;
        private GameObject socketObj;
        private MethodInfo setBuildType;
        private object previousBuildType;

        [SetUp]
        public void SetUp() {
            if (!BuildTargetUtils.IsDesktop()) Assert.Ignore("Requires desktop SPS baking");
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
            socketObj = new GameObject("Socket");
            socketObj.transform.SetParent(avatar.transform, false);
            socketObj.AddComponent<VRCFuryHapticSocket>();

            var buildType = ReflectionUtils.GetTypeFromAnyAssembly("VRC.SDKBase.Editor.VRC_SdkBuilder")
                ?.GetProperty("ActiveBuildType", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            setBuildType = buildType?.GetSetMethod(true);
            if (setBuildType == null) Assert.Ignore("This VRChat SDK does not say when it is publishing");
            previousBuildType = buildType.GetValue(null);
            setBuildType.Invoke(null, new[] { Enum.Parse(buildType.PropertyType, "Publish") });
            Assert.That(IsActuallyUploadingHook.IsPublishing(), Is.True, "the publish could not be simulated");
        }

        [TearDown]
        public void TearDown() {
            setBuildType?.Invoke(null, new[] { previousBuildType });
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) UnityEngine.Object.DestroyImmediate(avatar);
        }

        [Test]
        public void AnAvatarWithoutABlueprintIdBuilds() {
            AssertBuilds();
        }

        [Test]
        public void AnAvatarWithMoreContactsThanVrchatAllowsBuilds() {
            var contacts = new GameObject("Contacts");
            contacts.transform.SetParent(avatar.transform, false);
            for (var i = 0; i < 300; i++) contacts.AddComponent<VRCContactSender>();
            AssertBuilds();
        }

        private void AssertBuilds() {
            var errors = SpsBuildTestUtil.Build(avatar);
            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error).Select(e => e.TheError.ToMessage()),
                Is.Empty, "SPS stopped the upload");
            Assert.That(socketObj.GetComponentsInChildren<VRCContactSender>(true), Is.Not.Empty,
                "the socket was not built");
        }
    }
}
