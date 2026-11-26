using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using VRC.Dynamics;
using VRC.SDKBase;

namespace Nrzk.ContactsPlayModeFixes {
    internal static class GestureManagerFixes {
        private const string Module = "BlackStartX.GestureManager.Editor.Modules.Vrc3.ModuleVrc3";

        // Gesture Manager gives contacts and PhysBones its own player ID, which is often negative.
        internal static void ApplyPlayerIdFix() {
            var module = Fixes.FindType(Module);
            if (module == null) return;
            var methods = new[] { "ReceiverBaseSetup", "SenderBaseSetup", "PhysBoneBaseSetup" }
                .Select(name => module.GetMethod(name, Fixes.AnyMember)).ToArray();
            if (methods.Any(method => method == null)) return;
            foreach (var method in methods) StripPlayerIdWrites(method);
        }

        internal static void ApplyAdvancedParameterBridge() {
            var receiverSetup = Fixes.FindType(Module)?.GetMethod("ReceiverBaseSetup", Fixes.AnyMember);
            if (receiverSetup == null) return;
            Fixes.harmony.Patch(receiverSetup, postfix: new HarmonyMethod(typeof(GestureManagerFixes), nameof(ReceiverBaseSetupPostfix)));
        }

        internal static void StripPlayerIdWrites(MethodBase method) {
            Fixes.harmony.Patch(method, transpiler: new HarmonyMethod(typeof(GestureManagerFixes), nameof(StripPlayerIdWritesTranspiler)));
        }

        private static IEnumerable<CodeInstruction> StripPlayerIdWritesTranspiler(IEnumerable<CodeInstruction> instructions) {
            foreach (var instruction in instructions) {
                if (instruction.opcode == OpCodes.Stfld
                    && instruction.operand is FieldInfo field
                    && field.Name == "playerId") {
                    // stfld takes the target object and the value off the stack.
                    instruction.opcode = OpCodes.Pop;
                    instruction.operand = null;
                    yield return instruction;
                    yield return new CodeInstruction(OpCodes.Pop);
                    continue;
                }
                yield return instruction;
            }
        }

        private static void ReceiverBaseSetupPostfix(object __instance, ContactReceiver receiver) {
            BridgeAdvancedParameters(__instance, receiver);
        }

        // Gesture Manager replaces only the main parameter access with one that reaches its animators.
        internal static void BridgeAdvancedParameters(object module, ContactReceiver receiver) {
            if (receiver.paramAccess == null || string.IsNullOrWhiteSpace(receiver.parameter)) return;
            var accessType = receiver.paramAccess.GetType();
            AdvancedContactParameters.Rebind(
                receiver, name => (IAnimParameterAccess)Activator.CreateInstance(accessType, module, name));
        }
    }
}
