using System;
using System.Collections.Generic;
using VRC.Dynamics;
using VRC.SDKBase;
using AdvancedParameter = VRC.Dynamics.ContactReceiver.AdvancedParameter;

namespace Nrzk.ContactsPlayModeFixes {
    internal static class AdvancedContactParameters {
        private static readonly (AdvancedParameter flag, string suffix)[] Outputs = {
            (AdvancedParameter.SenderType, "SenderType"),
            (AdvancedParameter.SenderLocalPosition, "SenderLocalPositionX"),
            (AdvancedParameter.SenderLocalPosition, "SenderLocalPositionY"),
            (AdvancedParameter.SenderLocalPosition, "SenderLocalPositionZ"),
            (AdvancedParameter.SenderLossyScale, "SenderLossyScaleX"),
            (AdvancedParameter.SenderLossyScale, "SenderLossyScaleY"),
            (AdvancedParameter.SenderLossyScale, "SenderLossyScaleZ"),
            (AdvancedParameter.SenderVelocity, "SenderVelocityX"),
            (AdvancedParameter.SenderVelocity, "SenderVelocityY"),
            (AdvancedParameter.SenderVelocity, "SenderVelocityZ"),
            (AdvancedParameter.SenderVelocity, "SenderVelocityMagnitude"),
            (AdvancedParameter.PointSeparation, "PointSeparation"),
            (AdvancedParameter.ProximitySpeed, "ProximitySpeed")
        };

        /** Makes a new access for every advanced output the receiver has turned on. */
        internal static void Rebind(ContactReceiver receiver, Func<string, IAnimParameterAccess> makeAccess) {
            if (string.IsNullOrWhiteSpace(receiver.parameter)) return;
            foreach (var (flag, suffix) in Outputs) {
                if ((receiver.advancedParameters & flag) == 0) continue;
                typeof(ContactReceiver).GetField("param_" + suffix, Fixes.AnyMember)
                    .SetValue(receiver, makeAccess(receiver.parameter + "_" + suffix));
            }
            if ((receiver.advancedParameters & AdvancedParameter.CollisionTags) == 0 || receiver.collisionTags == null) return;
            foreach (var tag in receiver.collisionTags) {
                if (string.IsNullOrWhiteSpace(tag)) continue;
                if (receiver.param_CollisionTags == null) receiver.param_CollisionTags = new Dictionary<string, IAnimParameterAccess>();
                if (receiver.param_CollisionTagsEnabledSet == null) receiver.param_CollisionTagsEnabledSet = new HashSet<string>();
                receiver.param_CollisionTags[tag] = makeAccess(receiver.parameter + "_CollisionTag_" + tag);
            }
        }
    }
}
