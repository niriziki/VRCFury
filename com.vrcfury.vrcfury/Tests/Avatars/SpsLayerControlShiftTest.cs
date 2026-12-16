using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using VF.Plugin.Passes;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;
using Object = UnityEngine.Object;

namespace VF.Tests {
    [Category("VRCFury")]
    public class SpsLayerControlShiftTest {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown() {
            foreach (var o in created) {
                if (o != null) Object.DestroyImmediate(o);
            }
            created.Clear();
        }

        private AnimatorController NewController(int layerCount) {
            var controller = new AnimatorController();
            created.Add(controller);
            for (var i = 0; i < layerCount; i++) controller.AddLayer("L" + i);
            return controller;
        }

        private VRCAnimatorLayerControl Control(VRC_AnimatorLayerControl.BlendableLayer playable, int layer) {
            var control = ScriptableObject.CreateInstance<VRCAnimatorLayerControl>();
            control.playable = playable;
            control.layer = layer;
            created.Add(control);
            return control;
        }

        [Test]
        public void ShiftsOnlyTheControlsPointingAtTheChangedController() {
            var fx = NewController(3);
            var gesture = NewController(2);

            var fxSelf = Control(VRC_AnimatorLayerControl.BlendableLayer.FX, 2);
            fx.layers[2].stateMachine.AddState("S").behaviours = new StateMachineBehaviour[] { fxSelf };

            var gestureSelf = Control(VRC_AnimatorLayerControl.BlendableLayer.Gesture, 1);
            var gestureToFxBefore = Control(VRC_AnimatorLayerControl.BlendableLayer.FX, 0);
            var gestureToFxNested = Control(VRC_AnimatorLayerControl.BlendableLayer.FX, 2);
            var gestureSm = gesture.layers[1].stateMachine;
            gestureSm.AddState("S").behaviours = new StateMachineBehaviour[] { gestureSelf };
            var nested = gestureSm.AddStateMachine("Nested");
            nested.behaviours = new StateMachineBehaviour[] { gestureToFxBefore };
            nested.AddState("S").behaviours = new StateMachineBehaviour[] { gestureToFxNested };

            var all = new RuntimeAnimatorController[] { fx, gesture };

            SpsOutputPass.ShiftLayerControls(all, VRCAvatarDescriptor.AnimLayerType.FX, 2, -1);
            Assert.That(fxSelf.layer, Is.EqualTo(1));
            Assert.That(gestureToFxNested.layer, Is.EqualTo(1));
            Assert.That(gestureToFxBefore.layer, Is.EqualTo(0));
            Assert.That(gestureSelf.layer, Is.EqualTo(1));

            SpsOutputPass.ShiftLayerControls(all, VRCAvatarDescriptor.AnimLayerType.Gesture, 0, 1);
            Assert.That(gestureSelf.layer, Is.EqualTo(2));
            Assert.That(fxSelf.layer, Is.EqualTo(1));
            Assert.That(gestureToFxNested.layer, Is.EqualTo(1));
            Assert.That(gestureToFxBefore.layer, Is.EqualTo(0));
        }
    }
}
