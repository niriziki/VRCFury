using System;
using System.Reflection;
using HarmonyLib;
using UnityEditor;
using UnityEngine;

namespace Nrzk.ContactsPlayModeFixes {
    internal static class Fixes {
        internal const string EnabledPref = "net.nrzk.contacts-playmode-fixes.enabled";
        internal const BindingFlags AnyMember =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        internal static readonly Harmony harmony = new Harmony("net.nrzk.contacts-playmode-fixes");

        internal static bool Enabled => EditorPrefs.GetBool(EnabledPref, true);

        [InitializeOnLoadMethod]
        private static void Init() {
            if (!Enabled) return;
#if !VRCSDK_HAS_UNIQUE_EDITOR_PLAYER_IDS
            Apply("the contact player ID fix", PlayerIdFix.Apply);
#endif
            Apply("the Gesture Manager player ID fix", GestureManagerFixes.ApplyPlayerIdFix);
            Apply("the Gesture Manager advanced parameter bridge", GestureManagerFixes.ApplyAdvancedParameterBridge);
            Apply("the Av3Emulator advanced parameter bridge", Av3EmulatorFixes.Apply);
        }

        internal static void Apply(string what, Action patch) {
            try {
                patch();
            } catch (Exception e) {
                Debug.LogWarning($"Contacts Play Mode Fixes: {what} was not applied: {(e.InnerException ?? e).Message}");
            }
        }

        internal static Type FindType(string fullName) {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                var type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }
    }
}
