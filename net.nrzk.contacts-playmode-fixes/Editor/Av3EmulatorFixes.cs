using System;
using HarmonyLib;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDKBase;

namespace Nrzk.ContactsPlayModeFixes {
    internal static class Av3EmulatorFixes {
        internal static void Apply() {
            var runtime = Fixes.FindType("Lyuma.Av3Emulator.Runtime.LyumaAv3Runtime") ?? Fixes.FindType("LyumaAv3Runtime");
            var method = runtime?.GetMethod("assignContactParameters", Fixes.AnyMember);
            if (method == null) return;
            Fixes.harmony.Patch(method, postfix: new HarmonyMethod(typeof(Av3EmulatorFixes), nameof(AssignContactParametersPostfix)));
        }

        private static void AssignContactParametersPostfix(object __instance, VRCContactReceiver[] behaviours) {
            BridgeAdvancedParameters(__instance, behaviours);
        }

        // Av3Emulator replaces only the main parameter access with one that reaches its animators.
        internal static void BridgeAdvancedParameters(object runtime, VRCContactReceiver[] receivers) {
            foreach (var receiver in receivers) {
                if (receiver == null || receiver.paramAccess == null || string.IsNullOrWhiteSpace(receiver.parameter)) continue;
                var accessType = receiver.paramAccess.GetType();
                var runtimeField = accessType.GetField("runtime", Fixes.AnyMember);
                var paramNameField = accessType.GetField("paramName", Fixes.AnyMember);
                if (runtimeField == null || paramNameField == null) continue;
                // Av3Emulator leaves some contacts of remote avatars alone.
                if (!ReferenceEquals(runtimeField.GetValue(receiver.paramAccess), runtime)) continue;
                AdvancedContactParameters.Rebind(receiver, name => {
                    var access = (IAnimParameterAccess)Activator.CreateInstance(accessType);
                    runtimeField.SetValue(access, runtime);
                    paramNameField.SetValue(access, name);
                    return access;
                });
            }
        }
    }
}
