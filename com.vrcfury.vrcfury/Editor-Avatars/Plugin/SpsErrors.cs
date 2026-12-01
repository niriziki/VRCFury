using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf;
using nadena.dev.ndmf.localization;
using UnityEditor.PackageManager;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using Action = VF.Model.StateAction.Action;

namespace VF.Plugin {
    /// <summary>
    /// Reports SPS configuration problems to the NDMF Console. Unlike a thrown exception,
    /// an error reported here carries a clickable reference to the offending object.
    /// </summary>
    internal static class SpsErrors {
        private const string DuplicateComponent = "spsndmf.duplicateComponent";
        private const string SyncedAap = "spsndmf.syncedAap";
        private const string UnsupportedAction = "spsndmf.unsupportedAction";
        internal const string PlugVertexCountChanged = "spsndmf.plugVertexCountChanged";
        internal const string StubComponent = "spsndmf.stubComponent";

        private static readonly Dictionary<string, string> English = new Dictionary<string, string> {
            { DuplicateComponent, "A GameObject has {2} \"{0}\" components" },
            { DuplicateComponent + ":description", "Only one \"{0}\" is allowed per GameObject." },
            { DuplicateComponent + ":hint", "Remove the extra components from the object below." },
            { SyncedAap, "Parameter \"{0}\" is driven by SPS but is network synced" },
            { SyncedAap + ":description", "An animated (AAP) parameter is overwritten locally on every client, so syncing it only wastes parameter space." },
            { SyncedAap + ":hint", "Uncheck \"Synced\" for this parameter in the avatar's Expression Parameters." },
            { UnsupportedAction, "The \"{0}\" action has no effect in SPS for NDMF" },
            { UnsupportedAction + ":description", "SPS for NDMF does not support this action, so the avatar is built as if the action were not there." },
            { UnsupportedAction + ":hint", "Remove the action from the object below." },
            { PlugVertexCountChanged, "The mesh of an SPS Plug lost or gained vertices after SPS processed it" },
            { PlugVertexCountChanged + ":description", "The plug will deform incorrectly. This happens when something removes vertices from the mesh at build time, such as a Modular Avatar Shape Changer set to Delete that is always on." },
            { PlugVertexCountChanged + ":hint", "Remove the setting that always deletes vertices from the mesh below." },
            { StubComponent, "SPS components from VRCFury Stub are not processed as they are" },
            { StubComponent + ":description", "SPS for NDMF does not build VRCFury Stub's SPS Plug and SPS Socket. SPSNDMF Migrator converts them at build time." },
            { StubComponent + ":hint", "Install SPSNDMF Migrator, or update it if it is already installed." },
        };

        private static readonly Dictionary<string, string> Japanese = new Dictionary<string, string> {
            { DuplicateComponent, "1つの GameObject に「{0}」が {2} 個付いています" },
            { DuplicateComponent + ":description", "「{0}」は1つの GameObject に1つしか付けられません。" },
            { DuplicateComponent + ":hint", "下のオブジェクトから余分なコンポーネントを削除してください。" },
            { SyncedAap, "パラメータ「{0}」は SPS が駆動していますが同期が有効です" },
            { SyncedAap + ":description", "アニメーションで書き込まれる(AAP)パラメータは各クライアントでローカルに上書きされるため、同期してもパラメータ容量を消費するだけです。" },
            { SyncedAap + ":hint", "アバターの Expression Parameters でこのパラメータの Synced を外してください。" },
            { UnsupportedAction, "「{0}」アクションは SPS for NDMF では効きません" },
            { UnsupportedAction + ":description", "SPS for NDMF はこのアクションに対応していないため、アバターはこのアクションが無いものとしてビルドされます。" },
            { UnsupportedAction + ":hint", "下のオブジェクトからこのアクションを削除してください。" },
            { PlugVertexCountChanged, "SPS Plug のメッシュの頂点が、SPS の処理の後で増減しました" },
            { PlugVertexCountChanged + ":description", "このままでは Plug の変形が崩れます。ビルド時にメッシュから頂点を削除する設定(常時オンの Modular Avatar Shape Changer の Delete など)があると起こります。" },
            { PlugVertexCountChanged + ":hint", "下のメッシュから頂点を常時削除する設定を外してください。" },
            { StubComponent, "VRCFury Stub の SPS コンポーネントは、このままでは処理されません" },
            { StubComponent + ":description", "SPS for NDMF は、VRCFury Stub の SPS Plug / SPS Socket をそのままではビルドしません。SPSNDMF Migrator があると、ビルド時に自動で変換されます。" },
            { StubComponent + ":hint", "SPSNDMF Migrator をインストールしてください。導入済みの場合は更新してください。" },
        };

        private static readonly Localizer localizer = new Localizer(
            "en",
            () => new List<(string, Func<string, string>)> {
                ("en", key => English.TryGetValue(key, out var v) ? v : null),
                ("ja", key => Japanese.TryGetValue(key, out var v) ? v : null),
            }
        );

        /// <summary>
        /// The Stub's Plug and Socket are separate types from SPS for NDMF's, so only the
        /// SPSNDMF Migrator converts them. Without it they would be silently ignored.
        /// </summary>
        public static void ReportStubComponents(GameObject avatarObject) {
            var isStubAssembly = new Dictionary<Assembly, bool>();
            foreach (var component in avatarObject.GetComponentsInChildren<MonoBehaviour>(true)) {
                if (component == null) continue;
                var type = component.GetType();
                if (type.Name != "VRCFuryHapticPlug" && type.Name != "VRCFuryHapticSocket") continue;
                if (!isStubAssembly.TryGetValue(type.Assembly, out var isStub)) {
                    isStub = PackageInfo.FindForAssembly(type.Assembly)?.name == "net.nrzk.vfstub";
                    isStubAssembly[type.Assembly] = isStub;
                }
                if (!isStub) continue;
                // The Migrator leaves a Stub component alone when its SPS for NDMF counterpart is already on the object.
                var counterpart = type.Name == "VRCFuryHapticPlug" ? typeof(VRCFuryHapticPlug) : typeof(VRCFuryHapticSocket);
                if (component.GetComponent(counterpart) != null) continue;
                ErrorReport.ReportError(localizer, ErrorSeverity.NonFatal, StubComponent, component.gameObject);
            }
        }

        public static void ReportSyncedAap(string paramName) {
            ErrorReport.ReportError(localizer, ErrorSeverity.NonFatal, SyncedAap, paramName);
        }

        public static void ReportPlugVertexCountChanged(GameObject owner) {
            ErrorReport.ReportError(localizer, ErrorSeverity.Error, PlugVertexCountChanged, owner);
        }

        /// <summary>
        /// Some actions only mark a parameter and leave the work to a service that
        /// SpsServiceFilter does not run, so they would silently do nothing.
        /// </summary>
        public static void ReportUnsupportedActions(GameObject avatarObject) {
            foreach (var socket in avatarObject.GetComponentsInChildren<VRCFuryHapticSocket>(true)) {
                ReportUnsupportedActions(socket.gameObject,
                    socket.depthActions2.Select(d => d.actionSet).Append(socket.activeActions));
            }
            foreach (var plug in avatarObject.GetComponentsInChildren<VRCFuryHapticPlug>(true)) {
                ReportUnsupportedActions(plug.gameObject,
                    plug.depthActions2.Select(d => d.actionSet).Append(plug.postBakeActions));
            }
        }

        private static void ReportUnsupportedActions(GameObject owner, IEnumerable<State> states) {
            var actions = states.SelectMany(AllActions).ToArray();
            void ReportIfUsed<T>(string displayName) {
                if (!actions.OfType<T>().Any()) return;
                ErrorReport.ReportError(localizer, ErrorSeverity.NonFatal, UnsupportedAction, displayName, owner);
            }
            ReportIfUsed<DisableGesturesAction>("Disable Hand Controls");
            ReportIfUsed<WorldDropAction>("World Drop");
        }

        private static IEnumerable<Action> AllActions(State state) {
            if (state?.actions == null) yield break;
            foreach (var action in state.actions) {
                yield return action;
                var nested = action is SmoothLoopAction loop ? new[] { loop.state1, loop.state2 }
                    : action is FlipBookBuilderAction flipbook ? flipbook.pages.Select(page => page.state)
                    : Enumerable.Empty<State>();
                foreach (var inner in nested.SelectMany(AllActions)) yield return inner;
            }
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
