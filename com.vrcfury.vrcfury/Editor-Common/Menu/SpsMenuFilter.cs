using System.Collections.Generic;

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
    }
}
