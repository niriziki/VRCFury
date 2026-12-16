using UnityEditor;

namespace VF.Menu {
    /**
     * SPS-NDMF: upstream puts this toggle in a settings submenu whose name is translated.
     * It is registered here under a fixed path instead, next to this package's own settings.
     */
    internal static class SpsHapticsToggleMenuItem {
        private const string Path = "Tools/VRCFury/Settings/Enable SPS Haptics";

        [MenuItem(Path, priority = 1413)]
        private static void Click() {
            HapticsToggleMenuItem.Click();
        }

        [MenuItem(Path, true)]
        private static bool Validate() {
            UnityEditor.Menu.SetChecked(Path, HapticsToggleMenuItem.Get());
            return true;
        }
    }
}
