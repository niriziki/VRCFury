using System.Linq;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VF.Model.Feature;
using VF.Plugin;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF builds (through Transforming, so Modular Avatar has installed the menus) checking
    /// where the SPS menu toggles end up when some of them are placed individually.
    /// </summary>
    [Category("VRCFury")]
    public class SpsMenuItemsBuildTest {
        private GameObject avatar;
        private float nextZ;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
            nextZ = 0.1f;
        }

        [TearDown]
        public void TearDown() {
            if (avatar != null) Object.DestroyImmediate(avatar);
        }

        private GameObject NewChild(string name) {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform, false);
            obj.transform.localPosition = new Vector3(0, 1f, nextZ);
            nextZ += 0.1f;
            return obj;
        }

        private VRCFuryHapticSocket AddSocket(string name) {
            return NewChild(name).AddComponent<VRCFuryHapticSocket>();
        }

        private void AddSpsOptions(SpsOptions options) {
            NewChild("Options").AddComponent<VF.Model.VRCFury>().content = options;
        }

        private static void PlaceAtRoot(GameObject socketObject) {
            socketObject.AddComponent<VRCFurySpsSocketMenuItem>();
            socketObject.AddComponent<ModularAvatarMenuInstaller>();
        }

        private void Build() {
            Assert.That(SpsBuildTestUtil.Build(avatar).Where(e => e.TheError.Severity >= ErrorSeverity.Error),
                Is.Empty, "the build reported an error");
        }

        private VRCExpressionsMenu RootMenu => avatar.GetComponent<VRCAvatarDescriptor>().expressionsMenu;

        [TestCase(true)]
        [TestCase(false)]
        public void PlacedSocketToggleLeavesTheSpsFolder(bool active) {
            var placed = AddSocket("Placed");
            placed.gameObject.SetActive(active);
            var name = SpsMenuParameterNames.ForSocket(null, avatar, placed.gameObject);
            PlaceAtRoot(placed.gameObject);
            AddSocket("Other");
            Build();
            Assert.That(SpsBuildTestUtil.FindToggles(avatar, name), Is.EqualTo(new[] { new[] { "Placed" } }));
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "SPS", "Other"), Is.Not.Null);
            var param = avatar.GetComponent<VRCAvatarDescriptor>().expressionParameters.FindParameter(name);
            Assert.That(param.networkSynced, Is.True);
            Assert.That(param.valueType, Is.EqualTo(VRCExpressionParameters.ValueType.Bool));
        }

        [Test]
        public void NestedMenuNameLeavesNoEmptySubmenu() {
            var placed = AddSocket("Placed");
            placed.name = "Group/Inner";
            PlaceAtRoot(placed.gameObject);
            AddSocket("Other");
            Build();
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "SPS", "Group"), Is.Null);
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "Inner"), Is.Not.Null);
        }

        [Test]
        public void PlacingEverySocketWithoutAutoOrLegacyLeavesNoSpsFolder() {
            AddSpsOptions(new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            PlaceAtRoot(AddSocket("A").gameObject);
            PlaceAtRoot(AddSocket("B").gameObject);
            Build();
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "SPS"), Is.Null);
            Assert.That(RootMenu.controls.Select(c => c.name), Is.EquivalentTo(new[] { "A", "B" }));
        }

        [Test]
        public void RemainingSocketsFitOnOnePageAfterPlacing() {
            AddSpsOptions(new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            for (var i = 0; i < 9; i++) {
                var socket = AddSocket("S" + i);
                if (i < 3) PlaceAtRoot(socket.gameObject);
            }
            Build();
            var folder = SpsBuildTestUtil.FindControl(avatar, "SPS").subMenu;
            Assert.That(folder.controls.Select(c => c.name),
                Is.EquivalentTo(new[] { "S3", "S4", "S5", "S6", "S7", "S8" }));
        }

        [Test]
        public void PlacedToggleIconIsStillFixedUp() {
            var placed = AddSocket("Placed");
            placed.menuIcon = new Texture2D(512, 512);
            PlaceAtRoot(placed.gameObject);
            Build();
            var icon = SpsBuildTestUtil.FindControl(avatar, "Placed").icon;
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.width, Is.LessThanOrEqualTo(256));
            // Modular Avatar shrinks oversized icons too, so the size alone does not show which
            // fix-up the icon went through.
            Assert.That(VF.Utils.VrcfObjectFactory.DidCreate(icon), Is.True,
                "the icon did not go through the same fix-up as the rest of the SPS menu");
        }

        [Test]
        public void NoHoldingSubmenuIsLeftBehind() {
            PlaceAtRoot(AddSocket("Placed").gameObject);
            AddSocket("Other");
            Build();
            Assert.That(RootMenu.controls.Select(c => c.name), Is.EquivalentTo(new[] { "Placed", "SPS" }));
        }

        [Test]
        public void SocketWithoutMenuItemSettingShowsNothing() {
            var socket = AddSocket("Placed");
            socket.addMenuItem = false;
            PlaceAtRoot(socket.gameObject);
            Build();
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "Placed"), Is.Null);
            Assert.That(avatar.GetComponentsInChildren<VRCFurySpsSocketMenuItem>(true), Is.Empty);
        }

        [Test]
        public void UnconnectedPlacementRemovesTheToggleFromTheSpsFolder() {
            var placed = AddSocket("Placed");
            placed.gameObject.AddComponent<VRCFurySpsSocketMenuItem>();
            AddSocket("Other");
            Build();
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "SPS", "Other"), Is.Not.Null);
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "SPS", "Placed"), Is.Null);
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "Placed"), Is.Null);
        }
    }
}
