using System;
using System.Collections.Generic;
using nadena.dev.ndmf;
using nadena.dev.ndmf.localization;
using UnityEngine;
using VF.Component;

namespace VF.Plugin {
    /// <summary>
    /// Reports SPS configuration problems to the NDMF Console. Unlike a thrown exception,
    /// an error reported here carries a clickable reference to the offending object.
    /// </summary>
    internal static class SpsErrors {
        private const string DuplicateComponent = "spsndmf.duplicateComponent";
        private const string SyncedAap = "spsndmf.syncedAap";
        internal const string SocketMenuItemWithoutSocket = "spsndmf.socketMenuItemWithoutSocket";
        internal const string AmbiguousSocketMenuItem = "spsndmf.ambiguousSocketMenuItem";
        internal const string SocketMenuToggleNotFound = "spsndmf.socketMenuToggleNotFound";
        internal const string SpsMenusUnused = "spsndmf.spsMenusUnused";

        private static readonly Dictionary<string, string> English = new Dictionary<string, string> {
            { SpsMenusUnused, "SPS Menus is not used because SPS Options has a Path Override" },
            { SpsMenusUnused + ":description", "The SPS menu was placed at the Path Override of SPS Options instead of where this SPS Menus is." },
            { SpsMenusUnused + ":hint", "Clear the Path Override to place the menu with SPS Menus, or remove SPS Menus." },
            { SocketMenuItemWithoutSocket, "SPS Socket Menu Item has no SPS Socket on its GameObject" },
            { SocketMenuItemWithoutSocket + ":description", "It places the menu toggle of the SPS Socket on the same GameObject, so here it places nothing." },
            { SocketMenuItemWithoutSocket + ":hint", "Move it to the GameObject of the socket, or remove it." },
            { AmbiguousSocketMenuItem, "The menu toggle of this SPS Socket cannot be placed on its own" },
            { AmbiguousSocketMenuItem + ":description", "Another SPS Socket sits at the same path (the same name under the same parent), so their toggles cannot be told apart. Both were left in the SPS menu." },
            { AmbiguousSocketMenuItem + ":hint", "Rename one of the GameObjects so the paths differ." },
            { SocketMenuToggleNotFound, "The menu toggle of this SPS Socket was not found in the generated menu" },
            { SocketMenuToggleNotFound + ":description", "SPS Socket Menu Item could not find the toggle the build generated for its socket. This is a bug in SPSNDMF." },
            { SocketMenuToggleNotFound + ":hint", "Remove the SPS Socket Menu Item from the object below to build, and please report this." },
            { DuplicateComponent, "A GameObject has {2} \"{0}\" components" },
            { DuplicateComponent + ":description", "Only one \"{0}\" is allowed per GameObject." },
            { DuplicateComponent + ":hint", "Remove the extra components from the object below." },
            { SyncedAap, "Parameter \"{0}\" is driven by SPS but is network synced" },
            { SyncedAap + ":description", "An animated (AAP) parameter is overwritten locally on every client, so syncing it only wastes parameter space." },
            { SyncedAap + ":hint", "Uncheck \"Synced\" for this parameter in the avatar's Expression Parameters." },
        };

        private static readonly Dictionary<string, string> Japanese = new Dictionary<string, string> {
            { SpsMenusUnused, "SPS Options に Path Override があるため、SPS Menus は使われません" },
            { SpsMenusUnused + ":description", "SPS メニューは、この SPS Menus の位置ではなく SPS Options の Path Override の位置に置かれました。" },
            { SpsMenusUnused + ":hint", "SPS Menus の位置に置くには Path Override を空にしてください。そうでなければ SPS Menus を削除してください。" },
            { SocketMenuItemWithoutSocket, "SPS Socket Menu Item と同じ GameObject に SPS Socket がありません" },
            { SocketMenuItemWithoutSocket + ":description", "SPS Socket Menu Item は同じ GameObject にある SPS Socket のメニュー項目を配置するものなので、ここでは何も配置されません。" },
            { SocketMenuItemWithoutSocket + ":hint", "SPS Socket のある GameObject に移すか、削除してください。" },
            { AmbiguousSocketMenuItem, "この SPS Socket のメニュー項目は個別に配置できません" },
            { AmbiguousSocketMenuItem + ":description", "同じパス（同じ親の下の同じ名前）に別の SPS Socket があり、どちらのメニュー項目か区別できません。どちらも SPS メニューに残しました。" },
            { AmbiguousSocketMenuItem + ":hint", "パスが変わるように、どちらかの GameObject の名前を変えてください。" },
            { SocketMenuToggleNotFound, "この SPS Socket のメニュー項目が生成されたメニューに見つかりません" },
            { SocketMenuToggleNotFound + ":description", "SPS Socket Menu Item が、ビルドが Socket 用に生成したメニュー項目を見つけられませんでした。SPSNDMF の不具合です。" },
            { SocketMenuToggleNotFound + ":hint", "ビルドするには下のオブジェクトから SPS Socket Menu Item を削除してください。お手数ですがご報告をお願いします。" },
            { DuplicateComponent, "1つの GameObject に「{0}」が {2} 個付いています" },
            { DuplicateComponent + ":description", "「{0}」は1つの GameObject に1つしか付けられません。" },
            { DuplicateComponent + ":hint", "下のオブジェクトから余分なコンポーネントを削除してください。" },
            { SyncedAap, "パラメータ「{0}」は SPS が駆動していますが同期が有効です" },
            { SyncedAap + ":description", "アニメーションで書き込まれる(AAP)パラメータは各クライアントでローカルに上書きされるため、同期してもパラメータ容量を消費するだけです。" },
            { SyncedAap + ":hint", "アバターの Expression Parameters でこのパラメータの Synced を外してください。" },
        };

        private static readonly Localizer localizer = new Localizer(
            "en",
            () => new List<(string, Func<string, string>)> {
                ("en", key => English.TryGetValue(key, out var v) ? v : null),
                ("ja", key => Japanese.TryGetValue(key, out var v) ? v : null),
            }
        );

        public static void ReportSyncedAap(string paramName) {
            ErrorReport.ReportError(localizer, ErrorSeverity.NonFatal, SyncedAap, paramName);
        }

        public static void ReportSpsMenusUnused(GameObject spsMenusObj) {
            ErrorReport.ReportError(localizer, ErrorSeverity.NonFatal, SpsMenusUnused, spsMenusObj);
        }

        public static void ReportSocketMenuItemWithoutSocket(GameObject obj) {
            ErrorReport.ReportError(localizer, ErrorSeverity.NonFatal, SocketMenuItemWithoutSocket, obj);
        }

        public static void ReportAmbiguousSocketMenuItem(GameObject socketObj) {
            ErrorReport.ReportError(localizer, ErrorSeverity.Error, AmbiguousSocketMenuItem, socketObj);
        }

        public static void ReportSocketMenuToggleNotFound(GameObject socketObj) {
            ErrorReport.ReportError(localizer, ErrorSeverity.Error, SocketMenuToggleNotFound, socketObj);
        }

        /// <returns>false if the avatar must not be built</returns>
        public static bool CheckDuplicateComponents(GameObject avatarObject) {
            var plugsOk = ReportDuplicates<VRCFuryHapticPlug>(avatarObject, "SPS Plug");
            var socketsOk = ReportDuplicates<VRCFuryHapticSocket>(avatarObject, "SPS Socket");
            return plugsOk && socketsOk;
        }

        private static bool ReportDuplicates<T>(GameObject avatarObject, string displayName)
            where T : UnityEngine.Component {
            var ok = true;
            foreach (var t in avatarObject.GetComponentsInChildren<Transform>(true)) {
                var count = t.GetComponents<T>().Length;
                if (count < 2) continue;
                ErrorReport.ReportError(
                    localizer,
                    ErrorSeverity.Error,
                    DuplicateComponent,
                    displayName,
                    t.gameObject,
                    count
                );
                ok = false;
            }
            return ok;
        }
    }
}
