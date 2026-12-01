using System;
using VF.Utils;

namespace VF.Builder.Haptics {
    /**
     * SPS は Modular Avatar より前に動くため、Plug のレンダラー検出とボーンマスクで親をたどるときに
     * MA による移動先を先読みさせる差し込み口。MA を知る Editor-Avatars 側が登録する。
     */
    internal static class PlugHierarchy {
        public static Func<VFGameObject, VFGameObject> getMoveTarget;
        public static VFGameObject GetParent(VFGameObject obj) => getMoveTarget?.Invoke(obj) ?? obj.parent;
    }
}
