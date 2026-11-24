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
    /// Full NDMF builds checking where the SPS menu items that were not placed individually end
    /// up: at the Path Override of SPS Options, else at SPS Menus, else in a root "SPS" folder.
    /// The settings always come from SPS Options.
    /// </summary>
    [Category("VRCFury")]
    public class SpsMenusPlacementBuildTest {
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

        private VRCFurySpsMenus AddSpsMenus(string name) {
            var obj = NewChild(name);
            obj.AddComponent<ModularAvatarMenuInstaller>();
            return obj.AddComponent<VRCFurySpsMenus>();
        }

        // Everything reported at or above a warning, by key so the editor's language does not matter.
        private string[] BuildAndGetReports() {
            return SpsBuildTestUtil.Build(avatar)
                .Where(e => e.TheError.Severity >= ErrorSeverity.NonFatal)
                .Select(e => (e.TheError as SimpleError)?.TitleKey ?? e.TheError.ToMessage())
                .ToArray();
        }

        private VRCExpressionsMenu RootMenu => avatar.GetComponent<VRCAvatarDescriptor>().expressionsMenu;

        // The build consumes the socket, so the name has to be taken before it.
        private string ParameterName(VRCFuryHapticSocket socket) {
            return SpsMenuParameterNames.ForSocket(null, avatar, socket.gameObject);
        }

        private VRCExpressionParameters.Parameter BuiltParameter(string name) {
            return avatar.GetComponent<VRCAvatarDescriptor>().expressionParameters.FindParameter(name);
        }

        [Test]
        public void PathOverrideWinsOverSpsMenus() {
            AddSpsOptions(new SpsOptions { menuPath = "Custom" });
            AddSpsMenus("Elsewhere");
            AddSocket("Other");
            Assert.That(BuildAndGetReports(), Is.EqualTo(new[] { "spsndmf.spsMenusUnused" }));
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "Custom", "Other"), Is.Not.Null);
            Assert.That(RootMenu.controls.Select(c => c.name), Is.EqualTo(new[] { "Custom" }));
        }

        [Test]
        public void SpsMenusPlacesTheRest() {
            AddSpsMenus("Here");
            AddSocket("Other");
            Assert.That(BuildAndGetReports(), Is.Empty);
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "Here", "Other"), Is.Not.Null);
            Assert.That(RootMenu.controls.Select(c => c.name), Is.EqualTo(new[] { "Here" }));
        }

        [Test]
        public void SpsMenusWithoutAFolderPlacesTheItemsThemselves() {
            AddSpsOptions(new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            AddSpsMenus("Here").createParentMenu = false;
            AddSocket("Other");
            Assert.That(BuildAndGetReports(), Is.Empty);
            Assert.That(RootMenu.controls.Select(c => c.name), Is.EqualTo(new[] { "Other" }));
        }

        [Test]
        public void SpsOptionsSettingsApplyWithSpsMenus() {
            AddSpsOptions(new SpsOptions { saveSockets = true, menuIcon = new Texture2D(8, 8) });
            AddSpsMenus("Here");
            var parameter = ParameterName(AddSocket("Other"));
            Assert.That(BuildAndGetReports(), Is.Empty);
            Assert.That(BuiltParameter(parameter).saved, Is.True);
            // The icon is replaced by a compressed copy on the way, so compare what it shows.
            Assert.That(SpsBuildTestUtil.FindControl(avatar, "Here").icon.width, Is.EqualTo(8));
        }

        [Test]
        public void SpsMenusAloneUsesTheDefaults() {
            AddSpsMenus("Here");
            var parameter = ParameterName(AddSocket("Other"));
            Assert.That(BuildAndGetReports(), Is.Empty);
            Assert.That(BuiltParameter(parameter).saved, Is.False);
            var icon = SpsBuildTestUtil.FindControl(avatar, "Here").icon;
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.width, Is.GreaterThan(8));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SpsMenusWithNothingLeftShowsNothing(bool createParentMenu) {
            AddSpsOptions(new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            AddSpsMenus("Here").createParentMenu = createParentMenu;
            var placed = AddSocket("Placed").gameObject;
            placed.AddComponent<VRCFurySpsSocketMenuItem>();
            placed.AddComponent<ModularAvatarMenuInstaller>();
            Assert.That(BuildAndGetReports(), Is.Empty);
            Assert.That(RootMenu.controls.Select(c => c.name), Is.EqualTo(new[] { "Placed" }));
        }

        [Test]
        public void SpsMenusOnAnAvatarWithoutSpsShowsNothing() {
            AddSpsMenus("Here");
            Assert.That(BuildAndGetReports(), Is.Empty);
            var menu = RootMenu;
            Assert.That(menu == null || menu.controls.Count == 0, Is.True);
        }

        // Data saved before the settings moved to SPS Options still carries them.
        [Test]
        public void OldSerializedFieldsAreIgnored() {
            var menus = AddSpsMenus("Here");
            JsonUtility.FromJsonOverwrite(
                "{\"createParentMenu\":false,\"saveSockets\":true,\"legacyModeEnabledOnAvatarLoad\":false}", menus);
            Assert.That(menus.createParentMenu, Is.False);
            var parameter = ParameterName(AddSocket("Other"));
            Assert.That(BuildAndGetReports(), Is.Empty);
            Assert.That(BuiltParameter(parameter).saved, Is.False);
        }
    }
}
