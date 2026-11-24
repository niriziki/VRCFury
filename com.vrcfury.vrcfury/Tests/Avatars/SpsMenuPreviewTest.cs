using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VF.Model.Feature;
using VF.Plugin;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Tests {
    /// <summary>
    /// Before a build, the menu placement components show Modular Avatar's menu preview a
    /// prediction of what the build will hand them.
    /// </summary>
    [Category("VRCFury")]
    public class SpsMenuPreviewTest {
        private GameObject avatar;

        [SetUp]
        public void SetUp() {
            avatar = MaHierarchyResolverTest.BuildMinimalHumanoidAvatar();
        }

        [TearDown]
        public void TearDown() {
            if (avatar != null) Object.DestroyImmediate(avatar);
        }

        private GameObject NewChild(string name) {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform, false);
            return obj;
        }

        private VRCFuryHapticSocket AddSocket(string name) {
            return NewChild(name).AddComponent<VRCFuryHapticSocket>();
        }

        private void AddSpsOptions(SpsOptions options) {
            NewChild("Options").AddComponent<VF.Model.VRCFury>().content = options;
        }

        private VRCFurySpsModeMenuItem AddMode(VRCFurySpsModeMenuItem.Mode mode) {
            var item = NewChild("Mode").AddComponent<VRCFurySpsModeMenuItem>();
            item.mode = mode;
            return item;
        }

        private static string[] Names(VRCExpressionsMenu menu) {
            return menu.controls.Select(c => c.name).ToArray();
        }

        [Test]
        public void SocketPreviewUsesTheSocketsMenuNameAndIcon() {
            var socket = AddSocket("Obj");
            socket.name = "Shown";
            socket.menuIcon = Texture2D.whiteTexture;
            var control = SpsMenuPreview.ForSocket(socket.gameObject.AddComponent<VRCFurySpsSocketMenuItem>());
            Assert.That(control.name, Is.EqualTo("Shown"));
            Assert.That(control.type, Is.EqualTo(VRCExpressionsMenu.Control.ControlType.Toggle));
            Assert.That(control.icon, Is.SameAs(Texture2D.whiteTexture));
        }

        // The build nests "Group/Inner" in a submenu; the toggle itself is the last part.
        [Test]
        public void SocketPreviewShowsTheLastPartOfANestedName() {
            var socket = AddSocket("Obj");
            socket.name = "Group/Inner";
            var control = SpsMenuPreview.ForSocket(socket.gameObject.AddComponent<VRCFurySpsSocketMenuItem>());
            Assert.That(control.name, Is.EqualTo("Inner"));
        }

        [Test]
        public void SocketPreviewIsEmptyWithoutMenuItemSetting() {
            var socket = AddSocket("Obj");
            socket.addMenuItem = false;
            Assert.That(SpsMenuPreview.ForSocket(socket.gameObject.AddComponent<VRCFurySpsSocketMenuItem>()), Is.Null);
        }

        [Test]
        public void SocketPreviewIsEmptyWithoutSocket() {
            Assert.That(SpsMenuPreview.ForSocket(NewChild("Stray").AddComponent<VRCFurySpsSocketMenuItem>()), Is.Null);
        }

        [Test]
        public void ModePreviewShowsWhatTheBuildGenerates() {
            AddSocket("Other");
            Assert.That(SpsMenuPreview.ForMode(AddMode(VRCFurySpsModeMenuItem.Mode.Auto)).name, Is.EqualTo("<b>Auto</b>"));
            Assert.That(SpsMenuPreview.ForMode(AddMode(VRCFurySpsModeMenuItem.Mode.LegacySupport)).name,
                Does.StartWith("<b>Legacy Support</b>"));
        }

        [Test]
        public void ModePreviewFollowsTheOptions() {
            AddSpsOptions(new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            AddSocket("Other");
            Assert.That(SpsMenuPreview.ForMode(AddMode(VRCFurySpsModeMenuItem.Mode.Auto)), Is.Null);
            Assert.That(SpsMenuPreview.ForMode(AddMode(VRCFurySpsModeMenuItem.Mode.LegacySupport)), Is.Null);
        }

        [Test]
        public void ModePreviewIsEmptyWithoutSockets() {
            Assert.That(SpsMenuPreview.ForMode(AddMode(VRCFurySpsModeMenuItem.Mode.Auto)), Is.Null);
            Assert.That(SpsMenuPreview.ForMode(AddMode(VRCFurySpsModeMenuItem.Mode.LegacySupport)), Is.Null);
        }

        [Test]
        public void ModePreviewUsesTheLabelAndIcon() {
            AddSocket("Other");
            var item = AddMode(VRCFurySpsModeMenuItem.Mode.Auto);
            item.label = "Mine";
            item.icon = Texture2D.whiteTexture;
            var control = SpsMenuPreview.ForMode(item);
            Assert.That(control.name, Is.EqualTo("Mine"));
            Assert.That(control.icon, Is.SameAs(Texture2D.whiteTexture));
        }

        [Test]
        public void MenusPreviewListsWhatIsNotPlaced() {
            AddSocket("A").gameObject.AddComponent<VRCFurySpsSocketMenuItem>();
            AddSocket("B");
            AddSocket("Hidden").addMenuItem = false;
            AddMode(VRCFurySpsModeMenuItem.Mode.Auto);
            var (menu, icon) = SpsMenuPreview.ForMenus(NewChild("Here").AddComponent<VRCFurySpsMenus>());
            var names = Names(menu);
            Assert.That(names, Has.Length.EqualTo(2));
            Assert.That(names[0], Is.EqualTo("B"));
            Assert.That(names[1], Does.StartWith("<b>Legacy Support</b>"));
            Assert.That(icon, Is.Not.Null, "the SPS folder has a default icon");
        }

        [Test]
        public void MenusPreviewStartsWithAutoLikeTheBuild() {
            AddSocket("B");
            var (menu, _) = SpsMenuPreview.ForMenus(NewChild("Here").AddComponent<VRCFurySpsMenus>());
            Assert.That(Names(menu)[0], Is.EqualTo("<b>Auto</b>"));
            Assert.That(Names(menu), Has.Length.EqualTo(3));
        }

        [Test]
        public void MenusPreviewUsesTheIconOfSpsOptions() {
            AddSpsOptions(new SpsOptions { menuIcon = Texture2D.whiteTexture });
            AddSocket("B");
            var (_, icon) = SpsMenuPreview.ForMenus(NewChild("Here").AddComponent<VRCFurySpsMenus>());
            Assert.That(icon, Is.SameAs(Texture2D.whiteTexture));
        }

        [Test]
        public void MenusPreviewIsEmptyWithPathOverride() {
            AddSpsOptions(new SpsOptions { menuPath = "Custom" });
            AddSocket("B");
            var (menu, _) = SpsMenuPreview.ForMenus(NewChild("Here").AddComponent<VRCFurySpsMenus>());
            Assert.That(menu, Is.Null);
        }

        [Test]
        public void MenusPreviewIsEmptyWhenNothingIsLeft() {
            AddSpsOptions(new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            AddSocket("A").gameObject.AddComponent<VRCFurySpsSocketMenuItem>();
            var (menu, _) = SpsMenuPreview.ForMenus(NewChild("Here").AddComponent<VRCFurySpsMenus>());
            Assert.That(menu, Is.Null);
        }

        // Modular Avatar asks again on every refresh of its preview.
        [Test]
        public void MenusPreviewReusesItsMenuAsset() {
            AddSocket("B");
            var menus = NewChild("Here").AddComponent<VRCFurySpsMenus>();
            var (first, _) = SpsMenuPreview.ForMenus(menus);
            AddSocket("C");
            var (second, _) = SpsMenuPreview.ForMenus(menus);
            Assert.That(second, Is.SameAs(first));
            Assert.That(Names(second), Has.Member("C"));
        }

        [Test]
        public void TheComponentsAreWiredToThePreview() {
            Assert.That(VRCFurySpsSocketMenuItem.getPreview, Is.Not.Null);
            Assert.That(VRCFurySpsModeMenuItem.getPreview, Is.Not.Null);
            Assert.That(VRCFurySpsMenus.getPreview, Is.Not.Null);
        }
    }
}
