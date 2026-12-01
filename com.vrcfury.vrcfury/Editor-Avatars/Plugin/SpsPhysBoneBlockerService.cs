using System;
using System.Collections.Generic;
using System.Reflection;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VF.Component;
using VF.Feature.Base;
using VF.Injector;
using VF.Utils;

namespace VF.Plugin {
    /**
     * Upstream takes plugs, sockets and every object it creates out of the PhysBones above them,
     * judged by the hierarchy at the time. Modular Avatar moves objects only after SPS has built,
     * so a PhysBone they end up under would keep them. MA's PhysBone Blocker does the same
     * exclusion after MA has moved everything, so SPS leaves one wherever upstream would exclude.
     */
    [VFService]
    internal class SpsPhysBoneBlockerService {
        [VFAutowired] private readonly VFGameObject avatarObject;

        private static readonly MethodInfo containsBonesUsedExternally = typeof(PhysboneUtils)
            .GetMethod("ContainsBonesUsedExternally", BindingFlags.NonPublic | BindingFlags.Static);

        [FeatureBuilderAction(FeatureOrder.BakeHapticPlugs, -1)]
        public void BlockPlugs() {
            foreach (var plug in avatarObject.GetComponentsInSelfAndChildren<VRCFuryHapticPlug>()) {
                BlockUnlessUsedExternally(plug.owner());
            }
        }

        [FeatureBuilderAction(FeatureOrder.Default, -1)]
        public void BlockSockets() {
            foreach (var socket in avatarObject.GetComponentsInSelfAndChildren<VRCFuryHapticSocket>()) {
                BlockUnlessUsedExternally(socket.owner());
            }
        }

        private static void BlockUnlessUsedExternally(VFGameObject owner) {
            if (containsBonesUsedExternally == null) {
                throw new Exception("PhysboneUtils.ContainsBonesUsedExternally was not found");
            }
            if ((bool)containsBonesUsedExternally.Invoke(null, new object[] { owner })) return;
            Block(owner);
        }

        internal static void BlockCreatedObjects(GameObject avatarObject, ISet<Transform> existing) {
            foreach (var t in avatarObject.GetComponentsInChildren<Transform>(true)) {
                if (existing.Contains(t) || !existing.Contains(t.parent)) continue;
                Block(t.gameObject);
            }
        }

        private static void Block(GameObject obj) {
            if (obj.GetComponent<ModularAvatarPBBlocker>() == null) {
                obj.AddComponent<ModularAvatarPBBlocker>();
            }
        }
    }
}
