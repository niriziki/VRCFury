using System;
using nadena.dev.modular_avatar.core.menu;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Component {
    [AddComponentMenu("VRCFury/SPS Mode Menu Item (VRCFury)")]
    internal class VRCFurySpsModeMenuItem : MenuSourceComponent {
        public enum Mode {
            Auto,
            [InspectorName("Legacy Mode")] LegacySupport
        }

        public Mode mode;
        [Multiline] public string label = "";
        public Texture2D icon;

        // Once the build has run, only what it handed over is shown, even if that is nothing.
        [NonSerialized] public bool built;
        [NonSerialized] public VRCExpressionsMenu.Control builtControl;
        public static Func<VRCFurySpsModeMenuItem, VRCExpressionsMenu.Control> getPreview;

        public override void Visit(NodeContext context) {
            var control = built ? builtControl : getPreview?.Invoke(this);
            if (control != null) context.PushControl(control);
        }
    }
}
