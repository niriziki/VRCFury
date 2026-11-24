using System;
using nadena.dev.modular_avatar.core.menu;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Component {
    [AddComponentMenu("VRCFury/SPS Socket Menu Item (VRCFury)")]
    internal class VRCFurySpsSocketMenuItem : MenuSourceComponent {
        [NonSerialized] public VRCExpressionsMenu.Control builtControl;
        public static Func<VRCFurySpsSocketMenuItem, VRCExpressionsMenu.Control> getPreview;

        public override void Visit(NodeContext context) {
            var control = builtControl ?? getPreview?.Invoke(this);
            if (control != null) context.PushControl(control);
        }
    }
}
