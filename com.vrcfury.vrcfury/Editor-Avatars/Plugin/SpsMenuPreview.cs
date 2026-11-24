using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using VF.Component;
using VF.Inspector;
using VF.Model.Feature;
using VF.Utils;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace VF.Plugin {
    /**
     * What the menu placement components show in Modular Avatar's menu preview before a build: a
     * prediction of the items the build will hand them. The conditions and labels mirror
     * BakeHapticSocketsService and SpsOptionsService.
     *
     * It is an approximation in two ways: sockets sharing a menu name are not numbered, and a
     * socket whose menu name nests it in a submenu ("Group/Name") is listed by its last part.
     */
    internal static class SpsMenuPreview {
        private const string AutoLabel = "<b>Auto</b>";
        private const string LegacyLabel = "<b>Legacy Support</b>\n<size=20>DPS/TPS/SPS1/SPS2\nOne socket at a time";

        // Modular Avatar asks again whenever its preview refreshes, so each SPS Menus keeps one menu.
        private static readonly ConditionalWeakTable<VRCFurySpsMenus, VRCExpressionsMenu[]> previewMenus =
            new ConditionalWeakTable<VRCFurySpsMenus, VRCExpressionsMenu[]>();

        [VFInit]
        private static void Init() {
            VRCFurySpsSocketMenuItem.getPreview = ForSocket;
            VRCFurySpsModeMenuItem.getPreview = ForMode;
            VRCFurySpsMenus.getPreview = ForMenus;
        }

        internal static VRCExpressionsMenu.Control ForSocket(VRCFurySpsSocketMenuItem item) {
            var socket = item.GetComponent<VRCFuryHapticSocket>();
            return socket != null && socket.addMenuItem ? ForSocket(socket) : null;
        }

        private static VRCExpressionsMenu.Control ForSocket(VRCFuryHapticSocket socket) {
            var path = MenuManager.SplitPath(VRCFuryHapticSocketEditor.GetMenuName(socket));
            return Toggle(path.LastOrDefault() ?? "", socket.menuIcon?.Get());
        }

        internal static VRCExpressionsMenu.Control ForMode(VRCFurySpsModeMenuItem item) {
            var auto = item.mode == VRCFurySpsModeMenuItem.Mode.Auto;
            if (!(auto ? HasAuto(item) : HasLegacySupport(item))) return null;
            return Toggle(
                string.IsNullOrWhiteSpace(item.label) ? (auto ? AutoLabel : LegacyLabel) : item.label,
                item.icon);
        }

        internal static (VRCExpressionsMenu menu, Texture2D icon) ForMenus(VRCFurySpsMenus menus) {
            var options = SpsSuppliedParameters.GetOptions(menus);
            if (!string.IsNullOrWhiteSpace(options.menuPath)) return default;

            var root = AvatarRoot(menus);
            var placedModes = root.GetComponentsInChildren<VRCFurySpsModeMenuItem>(true)
                .Select(item => item.mode).ToArray();
            var controls = new List<VRCExpressionsMenu.Control>();
            if (HasAuto(menus) && !placedModes.Contains(VRCFurySpsModeMenuItem.Mode.Auto)) {
                controls.Add(Toggle(AutoLabel, null));
            }
            controls.AddRange(root.GetComponentsInChildren<VRCFuryHapticSocket>(true)
                .Where(socket => socket.addMenuItem && socket.GetComponent<VRCFurySpsSocketMenuItem>() == null)
                .Select(ForSocket));
            if (HasLegacySupport(menus) && !placedModes.Contains(VRCFurySpsModeMenuItem.Mode.LegacySupport)) {
                controls.Add(Toggle(LegacyLabel, null));
            }
            if (controls.Count == 0) return default;

            var holder = previewMenus.GetValue(menus, _ => new VRCExpressionsMenu[1]);
            if (holder[0] == null) {
                holder[0] = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
                holder[0].hideFlags = HideFlags.HideAndDontSave;
            }
            holder[0].controls = controls;
            return (holder[0], options.menuIcon?.Get() ?? VRCFuryEditorUtils.GetResource<Texture2D>("sps_icon.png"));
        }

        private static bool HasAuto(UnityEngine.Component component) {
            return SpsSuppliedParameters.GetOptions(component).autoModeAvailable
                && AvatarRoot(component).GetComponentsInChildren<VRCFuryHapticSocket>(true)
                    .Any(socket => socket.addMenuItem && socket.enableAuto);
        }

        private static bool HasLegacySupport(UnityEngine.Component component) {
            var options = SpsSuppliedParameters.GetOptions(component);
            var root = AvatarRoot(component);
            return options.NeedsLegacyMode && root.GetComponentInChildren<VRCFuryHapticSocket>(true) != null
                || options.legacySocketCompatibility && options.addDpsTipLight
                    && root.GetComponentInChildren<VRCFuryHapticPlug>(true) != null;
        }

        private static Transform AvatarRoot(UnityEngine.Component component) {
            var avatar = component.GetComponentInParent<VRCAvatarDescriptor>(true);
            return avatar != null ? avatar.transform : component.transform.root;
        }

        private static VRCExpressionsMenu.Control Toggle(string name, Texture2D icon) {
            return new VRCExpressionsMenu.Control {
                name = name,
                icon = icon,
                type = VRCExpressionsMenu.Control.ControlType.Toggle
            };
        }
    }
}
