using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VF.Exceptions;
using VF.Hooks;
using VF.Menu;
using VF.Model.Feature;
using VRC.SDK3.Avatars.Components;

namespace VF.Tests {
    [Category("VRCFury")]
    public class SpsOptionsMenuItemTest {
        private GameObject avatar;
        private GameObject child;

        [SetUp]
        public void SetUp() {
            avatar = new GameObject("avatar");
            avatar.AddComponent<VRCAvatarDescriptor>();
            child = new GameObject("child");
            child.transform.SetParent(avatar.transform);
        }

        [TearDown]
        public void TearDown() {
            if (avatar != null) Object.DestroyImmediate(avatar);
        }

        private VF.Model.VRCFury[] Containers => avatar.GetComponentsInChildren<VF.Model.VRCFury>(true);

        [Test]
        public void CreatesSpsOptionsOnTheAvatarRoot() {
            var created = SpsOptionsMenuItem.CreateOrFind(child.transform, out var alreadyExisted);
            Assert.That(alreadyExisted, Is.False);
            Assert.That(created.gameObject, Is.SameAs(avatar));
            Assert.That(created.content, Is.InstanceOf<SpsOptions>());
            Assert.That(Containers, Is.EqualTo(new[] { created }));
        }

        [Test]
        public void ReturnsTheExistingOne() {
            var first = SpsOptionsMenuItem.CreateOrFind(avatar.transform, out _);
            var second = SpsOptionsMenuItem.CreateOrFind(child.transform, out var alreadyExisted);
            Assert.That(alreadyExisted, Is.True);
            Assert.That(second, Is.SameAs(first));
            Assert.That(Containers, Has.Length.EqualTo(1));
        }

        // The build takes SPS Options from anywhere inside the avatar.
        [Test]
        public void FindsOneThatIsNotOnTheRoot() {
            var existing = child.AddComponent<VF.Model.VRCFury>();
            existing.content = new SpsOptions();
            var found = SpsOptionsMenuItem.CreateOrFind(avatar.transform, out var alreadyExisted);
            Assert.That(alreadyExisted, Is.True);
            Assert.That(found, Is.SameAs(existing));
            Assert.That(Containers, Has.Length.EqualTo(1));
        }

        [Test]
        public void ThrowsWithoutAnAvatar() {
            var stray = new GameObject("stray");
            try {
                Assert.Throws<VRCFBuilderException>(() => SpsOptionsMenuItem.CreateOrFind(stray.transform, out _));
                Assert.Throws<VRCFBuilderException>(() => SpsOptionsMenuItem.CreateOrFind(null, out _));
            } finally {
                Object.DestroyImmediate(stray);
            }
        }

        [Test]
        public void MenuFilterTellsWhetherRegisteredMenusAreGone() {
            var registered = MenuItems.GetToolsPath(MenuItems.Sps, "menuItems.createSocket");
            EditorMenuHook.RefreshCommandMenus();
            Assert.That(SpsMenuFilter.AnyMissing(new[] { registered }), Is.False);
            Assert.That(SpsMenuFilter.AnyMissing(new[] { registered, registered + " (none)" }), Is.True);
        }
    }
}
