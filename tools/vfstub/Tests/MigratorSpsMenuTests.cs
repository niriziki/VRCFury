using System;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using NUnit.Framework;
using Nrzk.SpsMigrator;
using Nrzk.SpsMigrator.Convert;
using Nrzk.SpsMigrator.Reflection;
using UnityEngine;
using VF.Model.Feature;
using VRC.SDK3.Avatars.Components;

namespace VfStubTests {
    /**
     * The manual conversion carries SPS Options as it is. SPS Menus has no VRCFury counterpart: on the way to
     * VRCFury it survives only as the Path Override, and the individual placement components are left alone.
     */
    public class MigratorSpsMenuTests : TempSceneFixture {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private GameObject root;

        [SetUp]
        public void SetUp() {
            root = NewObject("root");
        }

        private GameObject Child(string name) {
            var go = NewObject(name);
            go.transform.SetParent(root.transform, false);
            return go;
        }

        private static object Get(object obj, string field) => obj.GetType().GetField(field, Flags).GetValue(obj);
        private static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Flags).SetValue(obj, value);

        private ConversionPlan Convert(bool vrcfToSpsNdmf) {
            var plan = MigratorWindow.BuildPlan(root, vrcfToSpsNdmf, false, false, false);
            MigratorWindow.Execute(root, vrcfToSpsNdmf, false, false, false, plan, new BuildConversionOps());
            return plan;
        }

        private void AddVrcfOptions(GameObject go, SpsOptions options) {
            var container = go.AddComponent<VF.Model.VRCFury>();
            container.content = options;
            StubTestUtil.SetLatestVersions(container);
        }

        private void AddSpsNdmfOptions(GameObject go, string menuPath, bool saveSockets) {
            var container = go.AddComponent(PackageBinding.SpsNdmfVrcFuryType);
            var options = Activator.CreateInstance(PackageBinding.SpsNdmfSpsOptionsType);
            Set(options, "menuPath", menuPath);
            Set(options, "saveSockets", saveSockets);
            Set(container, "content", options);
            StubTestUtil.SetLatestVersions(container);
        }

        private SpsOptions[] VrcfOptions() {
            return root.GetComponentsInChildren<VF.Model.VRCFury>(true)
                .Select(c => c.content).OfType<SpsOptions>().ToArray();
        }

        [Test]
        public void SpsOptionsKeepsItsPathOverrideAndNoSpsMenusIsMade() {
            AddVrcfOptions(root, new SpsOptions { menuPath = "Body/SPS", legacyModeAvailable = false });

            Convert(vrcfToSpsNdmf: true);

            Assert.That(root.GetComponent<VF.Model.VRCFury>() == null, "the source SPS Options was not removed");
            var converted = Get(root.GetComponent(PackageBinding.SpsNdmfVrcFuryType), "content");
            Assert.That(converted.GetType(), Is.EqualTo(PackageBinding.SpsNdmfSpsOptionsType));
            Assert.That(Get(converted, "menuPath"), Is.EqualTo("Body/SPS"));
            Assert.That(Get(converted, "legacyModeAvailable"), Is.EqualTo(false));
            Assert.That(root.GetComponentsInChildren(PackageBinding.SpsNdmfSpsMenusType, true), Is.Empty);
            Assert.That(root.transform.childCount, Is.EqualTo(0));
        }

        [Test]
        public void SpsMenusBecomesThePathOverrideOnTheWayBack() {
            Child("Here").AddComponent(PackageBinding.SpsNdmfSpsMenusType);

            Convert(vrcfToSpsNdmf: false);

            Assert.That(VrcfOptions().Select(o => o.menuPath), Is.EqualTo(new[] { "Here" }));
            Assert.That(root.GetComponentsInChildren(PackageBinding.SpsNdmfSpsMenusType, true), Is.Empty);
            Assert.That(root.transform.childCount, Is.EqualTo(0), "the object that only held SPS Menus was kept");
        }

        [Test]
        public void SpsMenusFillsTheEmptyPathOverrideOfTheConvertedSpsOptions() {
            AddSpsNdmfOptions(root, "", saveSockets: true);
            Child("Here").AddComponent(PackageBinding.SpsNdmfSpsMenusType);

            Convert(vrcfToSpsNdmf: false);

            var options = VrcfOptions();
            Assert.That(options.Select(o => o.menuPath), Is.EqualTo(new[] { "Here" }));
            Assert.That(options[0].saveSockets, Is.True);
        }

        [Test]
        public void ExistingPathOverrideIsNotReplacedOnTheWayBack() {
            AddSpsNdmfOptions(root, "Custom", saveSockets: false);
            Child("Here").AddComponent(PackageBinding.SpsNdmfSpsMenusType);

            Convert(vrcfToSpsNdmf: false);

            Assert.That(VrcfOptions().Select(o => o.menuPath), Is.EqualTo(new[] { "Custom" }));
            Assert.That(root.GetComponentsInChildren(PackageBinding.SpsNdmfSpsMenusType, true), Is.Empty);
        }

        [Test]
        public void SpsMenusWithoutAFolderLeavesThePathOverrideEmpty() {
            Set(Child("Here").AddComponent(PackageBinding.SpsNdmfSpsMenusType), "createParentMenu", false);

            Convert(vrcfToSpsNdmf: false);

            Assert.That(VrcfOptions(), Is.Empty);
            Assert.That(root.GetComponentsInChildren(PackageBinding.SpsNdmfSpsMenusType, true), Is.Empty);
        }

        [Test]
        public void PlacementComponentsAreListedAsSkippedAndLeftAlone() {
            var socketGo = Child("socket");
            socketGo.AddComponent(PackageBinding.SpsNdmfSocketType);
            socketGo.AddComponent(PackageBinding.SpsNdmfSocketMenuItemType);
            Child("auto").AddComponent(PackageBinding.SpsNdmfModeMenuItemType);

            var plan = Convert(vrcfToSpsNdmf: false);

            foreach (var type in new[] { PackageBinding.SpsNdmfSocketMenuItemType, PackageBinding.SpsNdmfModeMenuItemType }) {
                var entry = plan.Entries.Single(e => e.SourceTypeName == type.FullName);
                Assert.That(entry.Outcome, Is.EqualTo(ConversionOutcome.Skipped));
                Assert.That(entry.Reason, Does.Contain("no VRCFury counterpart"));
                Assert.That(root.GetComponentsInChildren(type, true), Has.Length.EqualTo(1));
            }
        }

        // A stub socket only becomes an SPSNDMF socket during the build, after the placement was authored.
        [Test]
        public void StubSocketIsPlacedByItsSocketMenuItemAfterBuildTimeConversion() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            root.AddComponent<Animator>();
            var descriptor = root.AddComponent<VRCAvatarDescriptor>();
            AddVrcfOptions(root, new SpsOptions { autoModeAvailable = false, legacyModeAvailable = false });
            var socketGo = Child("Other");
            socketGo.transform.localPosition = new Vector3(0, 1f, 0.1f);
            var socket = socketGo.AddComponent<VF.Component.VRCFuryHapticSocket>();
            StubTestUtil.SetLatestVersions(socket);
            socketGo.AddComponent(PackageBinding.SpsNdmfSocketMenuItemType);
            socketGo.AddComponent(PackageBinding.MaMenuInstallerType);

            var process = typeof(BuildContext).Assembly.GetType("nadena.dev.ndmf.AvatarProcessor")
                .GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .First(m => {
                    var ps = m.GetParameters();
                    return m.Name == "ProcessAvatar" && ps.Length == 2
                        && ps[0].ParameterType == typeof(GameObject) && ps[1].ParameterType == typeof(BuildPhase);
                });
            var errors = ErrorReport.CaptureErrors(
                () => process.Invoke(null, new object[] { root, BuildPhase.Transforming }));
            Assert.That(
                errors.Where(e => e.TheError.Severity >= ErrorSeverity.NonFatal).Select(e => e.TheError.ToMessage()),
                Is.Empty);

            Assert.That(descriptor.expressionsMenu.controls.Select(c => c.name), Is.EqualTo(new[] { "Other" }));
        }
    }
}
