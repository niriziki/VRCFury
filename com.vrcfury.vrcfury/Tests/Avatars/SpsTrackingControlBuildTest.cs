using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;

namespace VF.Tests {
    /// <summary>
    /// Full NDMF build (through Transforming) of a socket that stops blinking while it is
    /// active, verifying that the layer switching eye tracking for it only acts when the
    /// action starts or stops (see SpsTrackingControlRefreshService).
    /// </summary>
    [Category("VRCFury")]
    public class SpsTrackingControlBuildTest {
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
        public void TrackingIsOnlySwitchedWhenTheSpsActionStartsOrStops() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            var socketObj = new GameObject("TestSocket");
            socketObj.transform.SetParent(avatar.transform, false);
            var socket = socketObj.AddComponent<VRCFuryHapticSocket>();
            socket.activeActions = new State { actions = { new BlockBlinkingAction() } };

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
            Assert.That(errors.Where(e => e.TheError.Severity >= ErrorSeverity.Error), Is.Empty,
                "the build reported an error");

            var fx = avatar.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Where(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX)
                .Select(l => l.animatorController)
                .FirstOrDefault(c => c != null) as AnimatorController;
            Assert.That(fx, Is.Not.Null, "no FX controller after build");

            var actor = fx.layers.FirstOrDefault(l => l.name.Contains("VRCF Tracking Control Actor"));
            Assert.That(actor, Is.Not.Null, "SPS no longer switches tracking for the action");
            var states = actor.stateMachine.states.Select(s => s.state).ToArray();

            var eyeModes = states
                .SelectMany(s => s.behaviours.OfType<VRCAnimatorTrackingControl>())
                .Select(c => c.trackingEyes)
                .ToArray();
            Assert.That(eyeModes, Does.Contain(VRC_AnimatorTrackingControl.TrackingType.Animation),
                "blinking is no longer stopped while the action is active");
            Assert.That(eyeModes, Does.Contain(VRC_AnimatorTrackingControl.TrackingType.Tracking),
                "blinking is no longer handed back when the action ends");

            var timed = states
                .SelectMany(s => s.transitions.Select(t => (from: s.name, t)))
                .Where(x => x.t.hasExitTime)
                .Select(x => $"{x.from} -> {(x.t.destinationState != null ? x.t.destinationState.name : "exit")}")
                .ToArray();
            Assert.That(timed, Is.Empty, "the layer still re-applies tracking on a timer");
        }
    }
}
