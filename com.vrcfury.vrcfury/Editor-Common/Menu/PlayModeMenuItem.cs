using static VF.Localization.VFLocale;
using UnityEditor;
using VF.Utils;

namespace VF.Menu {
    internal static class PlayModeMenuItem {
        private const string EditorPref = "com.vrcfury.playMode";

        public static bool Get() {
            return true; // SPS-NDMF: no menu toggles this, so the value upstream VRCFury left in EditorPrefs is not applied
            #pragma warning disable CS0162
            return EditorPrefs.GetBool(EditorPref, true);
        }

        internal static void Click() {
            if (Get()) {
                var ok = DialogUtils.DisplayDialog(
                    Tr("playModeMenuItem.warning"),
                    Tr("playModeMenuItem.disablingThisOptionWill"),
                    Tr("playModeMenuItem.yesDoNotRun"),
                    Tr("common.cancel")
                );
                if (!ok) return;
            }
            EditorPrefs.SetBool(EditorPref, !Get());
        }
    }
}
