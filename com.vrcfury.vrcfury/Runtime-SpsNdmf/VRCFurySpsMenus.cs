using System;
using nadena.dev.modular_avatar.core.menu;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Component {
    [AddComponentMenu("VRCFury/SPS Menus (VRCFury)")]
    internal class VRCFurySpsMenus : MenuSourceComponent {
        public bool createParentMenu = true;

        // Once the build has run, only what it handed over is shown, even if that is nothing.
        [NonSerialized] public bool built;
        [NonSerialized] public VRCExpressionsMenu builtMenu;
        [NonSerialized] public Texture2D builtIcon;
        public static Func<VRCFurySpsMenus, (VRCExpressionsMenu menu, Texture2D icon)> getPreview;

        public override void Visit(NodeContext context) {
            var (menu, icon) = built ? (builtMenu, builtIcon) : getPreview?.Invoke(this) ?? default;
            if (menu == null) return;
            if (createParentMenu) {
                context.PushControl(new VRCExpressionsMenu.Control {
                    name = gameObject.name,
                    type = VRCExpressionsMenu.Control.ControlType.SubMenu,
                    icon = icon,
                    subMenu = menu,
                });
            } else {
                context.PushMenuContents(menu);
            }
        }
    }
}
