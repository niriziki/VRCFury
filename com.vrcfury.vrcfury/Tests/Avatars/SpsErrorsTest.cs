using System.Linq;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using VF.Plugin;

namespace VF.Tests {
    [Category("VRCFury")]
    public class SpsErrorsTest {
        private GameObject avatar;

        [SetUp]
        public void SetUp() {
            avatar = new GameObject("avatar");
        }

        [TearDown]
        public void TearDown() {
            if (avatar != null) Object.DestroyImmediate(avatar);
        }

        private GameObject NewChild(string name) {
            var obj = new GameObject(name);
            obj.transform.SetParent(avatar.transform);
            return obj;
        }

        // An unresolved localization key renders as "<spsndmf.someKey>".
        [Test]
        public void MenuItemReportsResolveTheirTexts() {
            var obj = NewChild("socket");
            var errors = ErrorReport.CaptureErrors(() => {
                SpsErrors.ReportSocketMenuItemWithoutSocket(obj);
                SpsErrors.ReportAmbiguousSocketMenuItem(obj);
                SpsErrors.ReportSocketMenuToggleNotFound(obj);
                SpsErrors.ReportSpsMenusUnused(obj);
            });

            Assert.That(errors.Count, Is.EqualTo(4));
            foreach (var error in errors) {
                Assert.That(error.TheError.ToMessage(), Does.Not.Contain("<spsndmf."));
                Assert.That(((SimpleError)error.TheError).References.Length, Is.EqualTo(1));
            }
        }

        [Test]
        public void OneOfEachPasses() {
            NewChild("plug").AddComponent<VRCFuryHapticPlug>();
            NewChild("socket").AddComponent<VRCFuryHapticSocket>();

            var ok = false;
            var errors = ErrorReport.CaptureErrors(() => ok = SpsErrors.CheckDuplicateComponents(avatar));

            Assert.That(ok, Is.True);
            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void DuplicatePlugIsReported() {
            var obj = NewChild("plug");
            obj.AddComponent<VRCFuryHapticPlug>();
            obj.AddComponent<VRCFuryHapticPlug>();

            var ok = true;
            var errors = ErrorReport.CaptureErrors(() => ok = SpsErrors.CheckDuplicateComponents(avatar));

            Assert.That(ok, Is.False);
            Assert.That(errors.Count, Is.EqualTo(1));

            var error = (SimpleError)errors[0].TheError;
            Assert.That(error.Severity, Is.EqualTo(ErrorSeverity.Error));
            // Also proves the localization keys resolve; an unresolved key would
            // render as "<spsndmf.duplicateComponent>".
            Assert.That(error.ToMessage(), Does.Contain("SPS Plug").And.Contain("2"));
            Assert.That(error.References.Length, Is.EqualTo(1));
        }

        [Test]
        public void DuplicateSocketIsReported() {
            var obj = NewChild("socket");
            obj.AddComponent<VRCFuryHapticSocket>();
            obj.AddComponent<VRCFuryHapticSocket>();

            var ok = true;
            var errors = ErrorReport.CaptureErrors(() => ok = SpsErrors.CheckDuplicateComponents(avatar));

            Assert.That(ok, Is.False);
            Assert.That(errors.Count, Is.EqualTo(1));
            Assert.That(errors[0].TheError.ToMessage(), Does.Contain("SPS Socket"));
        }

        [Test]
        public void SupportedActionsAreNotReported() {
            var socket = NewChild("socket").AddComponent<VRCFuryHapticSocket>();
            socket.activeActions = new State { actions = { new ObjectToggleAction(), new BlockBlinkingAction() } };
            NewChild("plug").AddComponent<VRCFuryHapticPlug>();

            var errors = ErrorReport.CaptureErrors(() => SpsErrors.ReportUnsupportedActions(avatar));

            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void DisableHandControlsInSocketActiveAnimationsIsReported() {
            var socket = NewChild("socket").AddComponent<VRCFuryHapticSocket>();
            socket.activeActions = new State { actions = { new DisableGesturesAction() } };

            AssertUnsupportedActionWarning(socket.gameObject, "Disable Hand Controls");
        }

        [Test]
        public void WorldDropInSocketDepthAnimationsIsReported() {
            var socket = NewChild("socket").AddComponent<VRCFuryHapticSocket>();
            socket.depthActions2.Add(new VRCFuryHapticSocket.DepthActionNew {
                actionSet = new State { actions = { new WorldDropAction() } }
            });

            AssertUnsupportedActionWarning(socket.gameObject, "World Drop");
        }

        [Test]
        public void DisableHandControlsInPlugPostBakeActionsIsReported() {
            var plug = NewChild("plug").AddComponent<VRCFuryHapticPlug>();
            plug.postBakeActions = new State { actions = { new DisableGesturesAction() } };

            AssertUnsupportedActionWarning(plug.gameObject, "Disable Hand Controls");
        }

        [Test]
        public void WorldDropInPlugDepthAnimationsIsReported() {
            var plug = NewChild("plug").AddComponent<VRCFuryHapticPlug>();
            plug.depthActions2.Add(new VRCFuryHapticSocket.DepthActionNew {
                actionSet = new State { actions = { new WorldDropAction() } }
            });

            AssertUnsupportedActionWarning(plug.gameObject, "World Drop");
        }

        [Test]
        public void DisableHandControlsInsideSmoothLoopIsReported() {
            var socket = NewChild("socket").AddComponent<VRCFuryHapticSocket>();
            socket.activeActions = new State { actions = { new SmoothLoopAction {
                state1 = new State(),
                state2 = new State { actions = { new DisableGesturesAction() } }
            } } };

            AssertUnsupportedActionWarning(socket.gameObject, "Disable Hand Controls");
        }

        [Test]
        public void WorldDropInsideFlipbookBuilderIsReported() {
            var socket = NewChild("socket").AddComponent<VRCFuryHapticSocket>();
            socket.activeActions = new State { actions = { new FlipBookBuilderAction { pages = {
                new FlipBookBuilderAction.FlipBookPage { state = new State { actions = { new WorldDropAction() } } }
            } } } };

            AssertUnsupportedActionWarning(socket.gameObject, "World Drop");
        }

        [Test]
        public void TheSameActionTwiceOnOneComponentIsReportedOnce() {
            var socket = NewChild("socket").AddComponent<VRCFuryHapticSocket>();
            socket.activeActions = new State { actions = { new DisableGesturesAction(), new DisableGesturesAction() } };

            AssertUnsupportedActionWarning(socket.gameObject, "Disable Hand Controls");
        }

        [Test]
        public void StubSocketIsReported() {
            var stubSocket = FindStubSocketType();
            if (stubSocket == null) Assert.Ignore("VRCFury Stub is not installed");
            var obj = NewChild("stubSocket");
            obj.AddComponent(stubSocket);

            var errors = ErrorReport.CaptureErrors(() => SpsErrors.ReportStubComponents(avatar));

            Assert.That(errors.Count, Is.EqualTo(1));
            var error = (SimpleError)errors[0].TheError;
            Assert.That(error.Severity, Is.EqualTo(ErrorSeverity.NonFatal));
            Assert.That(error.TitleKey, Is.EqualTo(SpsErrors.StubComponent));
            Assert.That(error.References.Length, Is.EqualTo(1));
            Assert.That(error.References[0].Object, Is.EqualTo(obj));
        }

        [Test]
        public void SpsNdmfSocketIsNotReportedAsStub() {
            NewChild("socket").AddComponent<VRCFuryHapticSocket>();

            var errors = ErrorReport.CaptureErrors(() => SpsErrors.ReportStubComponents(avatar));

            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void StubSocketBesideSpsNdmfSocketIsNotReported() {
            var stubSocket = FindStubSocketType();
            if (stubSocket == null) Assert.Ignore("VRCFury Stub is not installed");
            var obj = NewChild("socket");
            obj.AddComponent(stubSocket);
            obj.AddComponent<VRCFuryHapticSocket>();

            var errors = ErrorReport.CaptureErrors(() => SpsErrors.ReportStubComponents(avatar));

            Assert.That(errors, Is.Empty);
        }

        [Test]
        public void StubSocketBesideSpsNdmfPlugIsReported() {
            var stubSocket = FindStubSocketType();
            if (stubSocket == null) Assert.Ignore("VRCFury Stub is not installed");
            var obj = NewChild("object");
            obj.AddComponent(stubSocket);
            obj.AddComponent<VRCFuryHapticPlug>();

            var errors = ErrorReport.CaptureErrors(() => SpsErrors.ReportStubComponents(avatar));

            Assert.That(errors.Count, Is.EqualTo(1));
        }

        private static System.Type FindStubSocketType() {
            return System.AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic
                    && UnityEditor.PackageManager.PackageInfo.FindForAssembly(a)?.name == "net.nrzk.vfstub")
                .SelectMany(a => a.GetTypes())
                .FirstOrDefault(t => t.Name == "VRCFuryHapticSocket");
        }

        private void AssertUnsupportedActionWarning(GameObject owner, string actionName) {
            var errors = ErrorReport.CaptureErrors(() => SpsErrors.ReportUnsupportedActions(avatar));

            Assert.That(errors.Count, Is.EqualTo(1));
            var error = (SimpleError)errors[0].TheError;
            // A warning: the avatar still builds, just without the action.
            Assert.That(error.Severity, Is.EqualTo(ErrorSeverity.NonFatal));
            Assert.That(error.ToMessage(), Does.Contain(actionName));
            Assert.That(error.References.Length, Is.EqualTo(1));
            Assert.That(error.References[0].Object, Is.EqualTo(owner));
        }
    }
}
