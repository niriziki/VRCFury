using System.Linq;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Builder.Haptics;
using VF.Component;
using VF.Utils;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Contact.Components;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of a humanoid avatar, whose humanoid rig the SPS
    /// build takes off every Animator while it runs. When the SPS build throws, NDMF files the
    /// exception and carries on with the remaining passes, and in play mode the avatar is used
    /// as it was left, so a half-built result must not reach Modular Avatar.
    /// </summary>
    [Category("VRCFury")]
    public class SpsBuildFailureTest {
        private GameObject avatar;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
        }

        [TearDown]
        public void TearDown() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            if (avatar != null) Object.DestroyImmediate(avatar);
        }

        [Test]
        public void FailedBuildKeepsTheAvatarHumanoidAndOutputsNothing() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            var animator = avatar.GetComponent<Animator>();
            var humanoid = animator.avatar;
            Assert.That(humanoid, Is.Not.Null, "the test avatar is not humanoid");

            // A deforming plug with no mesh to deform cannot be built.
            var plugObj = new GameObject("PlugWithoutMesh");
            plugObj.transform.SetParent(avatar.transform, false);
            plugObj.AddComponent<VRCFuryHapticPlug>();

            var menusObj = new GameObject("SpsMenus");
            menusObj.transform.SetParent(avatar.transform, false);
            menusObj.AddComponent<VRCFurySpsMenus>();
            menusObj.AddComponent<ModularAvatarMenuInstaller>();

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
            Assert.That(errors.Any(e => e.TheError.Severity >= ErrorSeverity.Error), Is.True,
                "the plug was expected to fail the build");

            Assert.That(animator.avatar, Is.SameAs(humanoid),
                "the avatar lost its humanoid rig, so locomotion and gestures would stop");
            Assert.That(avatar.transform.Find("SPS-NDMF Output"), Is.Null,
                "a half-built SPS was handed to Modular Avatar");
            Assert.That(avatar.GetComponentsInChildren<VRCFuryHapticPlug>(true), Is.Empty,
                "the plug component was left on the avatar");
            var menu = avatar.GetComponent<VRCAvatarDescriptor>().expressionsMenu;
            Assert.That(menu == null || menu.controls.All(c => c.name != "SpsMenus"),
                "the SPS Menus component showed up as an empty menu folder");
        }

        [Test]
        public void FailedBuildLeavesNoToggleBehind() {
            if (!BuildTargetUtils.IsDesktop()) Assert.Ignore("Requires desktop SPS baking");

            // A deforming plug with no mesh to deform cannot be built.
            var plugObj = new GameObject("PlugWithoutMesh");
            plugObj.transform.SetParent(avatar.transform, false);
            plugObj.AddComponent<VRCFuryHapticPlug>();

            // What a build that fails only after its menu is finished has left on the components.
            var socketObj = new GameObject("Socket");
            socketObj.transform.SetParent(avatar.transform, false);
            socketObj.AddComponent<VRCFuryHapticSocket>();
            socketObj.AddComponent<ModularAvatarMenuInstaller>();
            socketObj.AddComponent<VRCFurySpsSocketMenuItem>().builtControl = LeftBehind("LeftBehindSocket");

            var modeObj = new GameObject("Mode");
            modeObj.transform.SetParent(avatar.transform, false);
            modeObj.AddComponent<ModularAvatarMenuInstaller>();
            modeObj.AddComponent<VRCFurySpsModeMenuItem>().builtControl = LeftBehind("LeftBehindMode");

            var otherObj = new GameObject("NotSps");
            otherObj.transform.SetParent(avatar.transform, false);
            otherObj.AddComponent<ModularAvatarMenuInstaller>();
            otherObj.AddComponent<ModularAvatarMenuItem>().Control = new VRCExpressionsMenu.Control {
                type = VRCExpressionsMenu.Control.ControlType.Button,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = "" }
            };

            var errors = SpsBuildTestUtil.Build(avatar);
            // The exception names the plug it was building; the rest of its text is translated.
            Assert.That(errors.Any(e => e.TheError.Severity >= ErrorSeverity.Error
                    && e.TheError.ToMessage().Contains(plugObj.name)), Is.True,
                "the plug was expected to fail the build");

            Assert.That(SpsBuildTestUtil.FindControl(avatar, "NotSps"), Is.Not.Null,
                "the menu lost an item that has nothing to do with SPS");
            // Modular Avatar blanks the parameter of such a toggle, so it is found by its name.
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "LeftBehindSocket"), Is.Null,
                "the menu got a socket toggle for a parameter that SPS never handed over");
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "LeftBehindMode"), Is.Null,
                "the menu got a mode toggle for a parameter that SPS never handed over");
        }

        private static VRCExpressionsMenu.Control LeftBehind(string name) {
            return new VRCExpressionsMenu.Control {
                name = name,
                type = VRCExpressionsMenu.Control.ControlType.Toggle,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = "NotHandedOver" }
            };
        }

        [Test]
        public void BonesAreFoundWhileTheRigIsOff() {
            var hips = avatar.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            var socketObj = new GameObject("Socket");
            socketObj.transform.SetParent(hips, false);
            socketObj.AddComponent<VRCFuryHapticSocket>();

            SpsBuildTestUtil.Build(avatar);

            Assert.That(socketObj.GetComponentsInChildren<VRCContactSender>(true).SelectMany(s => s.collisionTags),
                Does.Contain(SpsTags.FormatSocket(SpsTags.HipsChannel)),
                "the socket on the hips was not given the hips channel");
        }
    }
}
