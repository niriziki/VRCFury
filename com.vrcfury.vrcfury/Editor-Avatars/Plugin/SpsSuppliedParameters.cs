using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf;
using UnityEngine;
using VF.Component;
using VF.Model.Feature;
using VRC.SDK3.Avatars.Components;

namespace VF.Plugin {
    /**
     * The synced parameters the build will add for a socket or plug, for editor tools estimating bit
     * usage. The real names get a build-order prefix (VF{n}_) that is only known during the build, so
     * these names are placeholders: hidden, prefixed so they cannot meet a user's parameter, and shared
     * between components wherever the build creates one parameter per avatar, so that NDMF merges them
     * the same way. A socket's global menu parameter keeps its name in the build, so it is supplied
     * as it is. The conditions mirror BakeHapticSocketsService and BakeHapticPlugsService;
     * parameters that are not network synced are left out.
     *
     * Also shipped in VRCFury Stub, whose components the migrator converts at build time.
     */
    internal static class SpsSuppliedParameters {
        private const string Prefix = "__SPSNDMF/";

        public static IEnumerable<ProvidedParameter> For(VRCFuryHapticSocket socket, PluginBase plugin) {
            if (socket.addMenuItem) {
                yield return string.IsNullOrWhiteSpace(socket.menuGlobalParameter)
                    ? SyncedBool(socket, plugin, $"Socket/{socket.GetInstanceID()}")
                    : SyncedBool(socket, plugin, socket.menuGlobalParameter, hidden: false);
            }
            if (GetOptions(socket).NeedsLegacyMode) yield return SyncedBool(socket, plugin, "Legacy");
        }

        public static IEnumerable<ProvidedParameter> For(VRCFuryHapticPlug plug, PluginBase plugin) {
            var options = GetOptions(plug);
            if (options.legacySocketCompatibility && options.addDpsTipLight) {
                yield return SyncedBool(plug, plugin, "Legacy");
            }
        }

        internal static SpsOptions GetOptions(UnityEngine.Component component) {
            var avatar = component.GetComponentInParent<VRCAvatarDescriptor>(true);
            var root = avatar != null ? avatar.transform : component.transform.root;
            return root.GetComponentsInChildren<VF.Model.VRCFury>(true)
                .Select(vf => vf.content).OfType<SpsOptions>().FirstOrDefault() ?? new SpsOptions();
        }

        private static ProvidedParameter SyncedBool(UnityEngine.Component source, PluginBase plugin, string name, bool hidden = true) {
            return new ProvidedParameter(hidden ? Prefix + name : name, ParameterNamespace.Animator, source, plugin,
                AnimatorControllerParameterType.Bool) {
                IsHidden = hidden,
                WantSynced = true
            };
        }
    }
}
