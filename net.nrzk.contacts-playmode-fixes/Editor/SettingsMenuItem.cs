using UnityEditor;

namespace Nrzk.ContactsPlayModeFixes {
    internal static class SettingsMenuItem {
        private const string Path = "Tools/Contacts Play Mode Fixes/Enabled";

        // The patches are applied while scripts load, so the change takes a reload to show.
        [MenuItem(Path)]
        private static void Click() {
            EditorPrefs.SetBool(Fixes.EnabledPref, !Fixes.Enabled);
            EditorUtility.RequestScriptReload();
        }

        [MenuItem(Path, true)]
        private static bool Validate() {
            Menu.SetChecked(Path, Fixes.Enabled);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
