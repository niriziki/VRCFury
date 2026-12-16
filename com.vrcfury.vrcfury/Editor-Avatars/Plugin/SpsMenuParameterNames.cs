using VF.Component;
using VF.Service;
using VF.Utils;

namespace VF.Plugin {
    /**
     * The names UniqueParamService gives the parameters behind the SPS menu toggles. They depend
     * only on the avatar's blueprint ID and the object's path, so a toggle can be found again in
     * the generated menu, and the same toggle keeps its name from one build to the next.
     */
    internal static class SpsMenuParameterNames {
        public static string ForSocket(string blueprintId, VFGameObject avatarObject, VFGameObject socketObject) =>
            $"VF_{UniqueParamService.Hash(blueprintId + "\0" + socketObject.GetPath(avatarObject))}_Socket";

        public static string ForSocket(string blueprintId, VFGameObject avatarObject, VRCFuryHapticSocket socket) =>
            string.IsNullOrWhiteSpace(socket.menuGlobalParameter)
                ? ForSocket(blueprintId, avatarObject, socket.owner())
                : socket.menuGlobalParameter;

        public static string ForAuto(string blueprintId) =>
            $"VF_{UniqueParamService.Hash(blueprintId)}_SpsAutoMode";

        public static string ForLegacySupport(string blueprintId) =>
            $"VF_{UniqueParamService.Hash(blueprintId)}_SpsLegacy";
    }
}
