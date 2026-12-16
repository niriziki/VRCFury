using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using VF.Hooks;

namespace VF.Menu {
    /**
     * SPS-NDMF: allowlist of the menu entries EditorMenuHook may register, by localization key.
     * Upstream registers every VRCFury tool, setting and component there. Only the SPS ones
     * belong in this package.
     */
    internal static class SpsMenuFilter {
        private static readonly HashSet<string> AllowedKeys = new HashSet<string> {
            // Tools/VRCFury/SPS
            "menuItems.createSocket",
            "menuItems.createPlug",
            "menuItems.upgradeLegacyHaptics",
            // GameObject/VRCFury
            "spsMenuItem.createSpsSocket",
            "spsMenuItem.createSpsPlug",
            // Component/VRCFury
            "vrcFuryHapticPlugEditor.spsPlug",
            "vrcFuryHapticSocketGizmo.spsSocket",
        };

        public static bool IsAllowed(string key) {
            return AllowedKeys.Contains(key);
        }

        private static bool checkPending;

        // VRCFury and VRCFury Stub carry the same menu hook. If each rebuilt its menus on every menu
        // change, the two would keep setting each other off.
        // Reading the menus can itself raise a menu change, without end while scripts reload, so the
        // check waits for the next editor tick instead of running inside the change.
        internal static void WhenAnyMissing(IEnumerable<string> paths, Action then) {
            if (checkPending) return;
            checkPending = true;
            EditorApplication.delayCall += () => {
                try {
                    if (AnyMissing(paths)) then();
                } finally {
                    checkPending = false;
                }
            };
        }

        internal static bool AnyMissing(IEnumerable<string> paths) {
            return paths.GroupBy(path => path.Substring(0, path.LastIndexOf('/'))).Any(group => {
                var present = EditorMenuHook.List(group.Key);
                return present == null || group.Except(present).Any();
            });
        }
    }
}
