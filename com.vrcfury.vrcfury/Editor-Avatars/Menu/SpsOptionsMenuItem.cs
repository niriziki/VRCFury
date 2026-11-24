using System.Linq;
using UnityEditor;
using UnityEngine;
using VF.Exceptions;
using VF.Model.Feature;
using VF.Utils;
using VRC.SDK3.Avatars.Components;

namespace VF.Menu {
    internal static class SpsOptionsMenuItem {
        [MenuItem("GameObject/VRCFury/Create SPS Options", priority = 43)]
        [MenuItem("Tools/VRCFury/SPS/Create SPS Options", priority = 1314)]
        public static void Run() {
            VRCFExceptionUtils.ErrorDialogBoundary(() => {
                var options = CreateOrFind(Selection.activeTransform, out var alreadyExisted);
                Selection.SetActiveObjectWithContext(options.gameObject, options.gameObject);
                DialogUtils.DisplayDialog(DialogTitle,
                    alreadyExisted
                        ? "SPS Options already exists on this avatar. Its object has been selected."
                        : "SPS Options created on the avatar root!",
                    "Ok");
            });
        }

        private const string DialogTitle = "VRCFury SPS";

        internal static VF.Model.VRCFury CreateOrFind(Transform selection, out bool alreadyExisted) {
            var avatar = selection != null ? selection.GetComponentInParent<VRCAvatarDescriptor>(true) : null;
            if (avatar == null) {
                throw new VRCFBuilderException(
                    "No avatar found. Please select your avatar (or any object inside it) first.");
            }

            var existing = avatar.GetComponentsInChildren<VF.Model.VRCFury>(true)
                .FirstOrDefault(c => c.content is SpsOptions);
            alreadyExisted = existing != null;
            if (alreadyExisted) return existing;

            var created = Undo.AddComponent<VF.Model.VRCFury>(avatar.gameObject);
            created.content = new SpsOptions();
            VF.Model.VRCFury.MarkDirty(created);
            return created;
        }
    }
}
