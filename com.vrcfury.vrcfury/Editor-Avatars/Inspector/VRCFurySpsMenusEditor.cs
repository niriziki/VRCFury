using nadena.dev.modular_avatar.core;
using nadena.dev.modular_avatar.core.menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using VF.Component;
using VF.Plugin;

namespace VF.Inspector {
    [CustomEditor(typeof(VRCFurySpsMenus))]
    internal class VRCFurySpsMenusEditor : UnityEditor.Editor {
        public override VisualElement CreateInspectorGUI() {
            var c = new VisualElement();
            c.Add(new IMGUIContainer(() => EditorGUILayout.HelpBox(
                "SPS Menus places the SPS menu, working like a MA Menu Item:" +
                " its menu position is where this object sits in the menu tree," +
                " and the submenu is named after this object." +
                " Items placed on their own with SPS Socket Menu Item or SPS Mode Menu Item are left out." +
                "\n\nThe settings of the menu, and the icon of the submenu, are in SPS Options.",
                MessageType.None)));
            c.Add(VRCFuryEditorUtils.Prop(serializedObject.FindProperty("createParentMenu"),
                "Create Parent Menu (submenu named after this object)"));
            c.Add(new IMGUIContainer(() => {
                var self = (VRCFurySpsMenus)target;
                if (self == null) return;
                if (!string.IsNullOrWhiteSpace(SpsSuppliedParameters.GetOptions(self).menuPath)) {
                    EditorGUILayout.HelpBox(
                        "SPS Options has a Path Override, so this SPS Menus is not used." +
                        " Clear the Path Override to place the menu here.",
                        MessageType.Warning);
                }
                SpsMenuConnectionGui.Draw(self.gameObject, "the SPS menu");
            }));
            return c;
        }
    }

    [CustomEditor(typeof(VRCFurySpsSocketMenuItem))]
    internal class VRCFurySpsSocketMenuItemEditor : UnityEditor.Editor {
        public override VisualElement CreateInspectorGUI() {
            var c = new VisualElement();
            c.Add(new IMGUIContainer(() => {
                EditorGUILayout.HelpBox(
                    "SPS Socket Menu Item places the menu toggle of the SPS Socket on this object," +
                    " working like a MA Menu Item: its menu position is where this object sits in the menu tree." +
                    " The name and icon are the ones set on the socket.",
                    MessageType.None);
                var self = (VRCFurySpsSocketMenuItem)target;
                if (self == null) return;
                var socket = self.GetComponent<VRCFuryHapticSocket>();
                if (socket == null) {
                    EditorGUILayout.HelpBox(
                        "There is no SPS Socket on this object, so nothing is placed." +
                        " Add this component to the object of the socket.",
                        MessageType.Warning);
                } else if (!socket.addMenuItem) {
                    EditorGUILayout.HelpBox(
                        "\"Enable Menu Toggle\" is off on this socket, so nothing is placed.",
                        MessageType.Info);
                }
                SpsMenuConnectionGui.Draw(self.gameObject, "this toggle");
            }));
            return c;
        }
    }

    [CustomEditor(typeof(VRCFurySpsModeMenuItem))]
    internal class VRCFurySpsModeMenuItemEditor : UnityEditor.Editor {
        public override VisualElement CreateInspectorGUI() {
            var c = new VisualElement();
            c.Add(new IMGUIContainer(() => EditorGUILayout.HelpBox(
                "SPS Mode Menu Item places the Auto or Legacy Support toggle of the SPS menu," +
                " working like a MA Menu Item: its menu position is where this object sits in the menu tree.",
                MessageType.None)));
            c.Add(VRCFuryEditorUtils.Prop(serializedObject.FindProperty("mode"), "Toggle"));
            c.Add(VRCFuryEditorUtils.Prop(serializedObject.FindProperty("label"),
                "Name (leave empty for the standard one)"));
            c.Add(VRCFuryEditorUtils.Prop(serializedObject.FindProperty("icon"), "Icon"));
            c.Add(new IMGUIContainer(() => {
                var self = (VRCFurySpsModeMenuItem)target;
                if (self == null) return;
                if (SpsMenuPreview.ForMode(self) == null) {
                    EditorGUILayout.HelpBox(
                        "This avatar does not get this toggle with its current sockets and SPS Options," +
                        " so nothing is placed.",
                        MessageType.Info);
                }
                SpsMenuConnectionGui.Draw(self.gameObject, "this toggle");
            }));
            return c;
        }
    }

    internal static class SpsMenuConnectionGui {
        public static void Draw(GameObject go, string what) {
            var hasInstaller = go.GetComponent<ModularAvatarMenuInstaller>() != null;
            var parentIsMenu = go.transform.parent != null
                               && go.transform.parent.GetComponent<MenuSource>() != null;
            if (hasInstaller && parentIsMenu) {
                EditorGUILayout.HelpBox(
                    "This object is inside a menu tree AND has a MA Menu Installer," +
                    $" so {what} may appear twice. Remove the MA Menu Installer.",
                    MessageType.Warning);
            } else if (!hasInstaller && !parentIsMenu) {
                EditorGUILayout.HelpBox(
                    "This object is not connected to the avatar's menu." +
                    " Move it under a MA Menu Item, or add a MA Menu Installer" +
                    " to install it to the menu root.",
                    MessageType.Info);
                if (GUILayout.Button("Add MA Menu Installer")) {
                    Undo.AddComponent<ModularAvatarMenuInstaller>(go);
                }
            }
        }
    }
}
