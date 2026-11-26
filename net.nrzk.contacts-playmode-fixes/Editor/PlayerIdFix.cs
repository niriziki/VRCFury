#if !VRCSDK_HAS_UNIQUE_EDITOR_PLAYER_IDS
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace Nrzk.ContactsPlayModeFixes {
    /**
     * The SDK uses the hash code of the avatar as the player ID of its contacts in the editor. It is
     * often negative, and material contacts clamp negative IDs to zero, so avatars stop being told apart.
     */
    internal static class PlayerIdFix {
        private static int nextPlayerId;
        private class PlayerId {
            public readonly int value = ++nextPlayerId;
        }
        private static readonly ConditionalWeakTable<Object, PlayerId> playerIds = new ConditionalWeakTable<Object, PlayerId>();

        private static int GetPlayerId(Object avatar) => playerIds.GetOrCreateValue(avatar).value;

        internal static void Apply() {
            var method = Fixes.FindType("VRC.SDK3.Avatars.AvatarDynamicsSetup")?.GetMethod("Contact_OnInitialize", Fixes.AnyMember);
            if (method == null) return;
            Fixes.harmony.Patch(method, transpiler: new HarmonyMethod(typeof(PlayerIdFix), nameof(Transpiler)));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) {
            var getPlayerId = typeof(PlayerIdFix).GetMethod(nameof(GetPlayerId), Fixes.AnyMember);
            foreach (var instruction in instructions) {
                if ((instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Call)
                    && instruction.operand is MethodInfo method
                    && method.Name == nameof(Object.GetHashCode)
                    && (method.DeclaringType == typeof(Object) || method.DeclaringType == typeof(object))) {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = getPlayerId;
                }
                yield return instruction;
            }
        }
    }
}
#endif
