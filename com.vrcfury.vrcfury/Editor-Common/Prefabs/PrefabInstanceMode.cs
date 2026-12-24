using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using VF.Component;
using VF.Inspector;
using VF.Model;
using VF.Upgradeable;
using VF.Utils;
using Object = UnityEngine.Object;

namespace VF.Prefabs {
    /**
     * A prefab instance's override list is written against one specific schema version, and unity offers no way to
     * migrate it. Upstream resolves this by refusing to let anything be overridden at all. The unlocked mode trades
     * that lock for an explicit whole-project migration which rewrites assets and override lists together
     * (see PrefabMigration).
     */
    [FilePath("ProjectSettings/SpsNdmfPrefabInstanceMode.asset", FilePathAttribute.Location.ProjectFolder)]
    internal class PrefabInstanceMode : ScriptableSingleton<PrefabInstanceMode> {
        [SerializeField] private bool unlocked;

        public static bool Unlocked {
            get => instance.unlocked;
            set {
                instance.unlocked = value;
                instance.Save(true);
            }
        }

        /**
         * Migrating one prefab asset on its own orphans the overrides that its instances carry, so in unlocked mode
         * migration may only run through PrefabMigration, which covers every instance in the same transaction.
         * A prefab opened for editing is that asset, though unity does not count its contents as part of a prefab.
         */
        public static bool ShouldSkipAutoUpgrade(VRCFuryComponent c) {
            return Unlocked && !(c is VRCFury)
                && (PrefabUtility.IsPartOfAnyPrefab(c) || PrefabStageUtility.GetPrefabStage(c.gameObject) != null);
        }

        /**
         * Runs upstream's own upgrade on a copy and reports whether it changed anything, so a migration that upstream
         * adds later is noticed without this class knowing about it. SyncExt is cleared so that the asset reference sync
         * (renames, restoring an emptied reference from its id, dropping a reference of the wrong type) is not
         * counted as a migration of the component.
         */
        public static bool IsUpToDate(VRCFuryComponent c) {
            var wasSyncExt = GuidWrapper.SyncExt;
            var wasRunningFakeUpgrade = VRCFury.RunningFakeUpgrade;
            var holder = EditorUtility.CreateGameObjectWithHideFlags("", HideFlags.HideAndDontSave);
            try {
                holder.SetActive(false);
                var copy = (VRCFuryComponent)holder.AddComponent(c.GetType());
                UnitySerializationUtils.CloneSerializable(c, copy);
                holder.transform.SetPositionAndRotation(c.transform.position, c.transform.rotation);
                holder.transform.localScale = c.transform.lossyScale;
                GuidWrapper.SyncExt = null;
                VRCFury.RunningFakeUpgrade = true;
                return !IUpgradeableUtility.UpgradeRecursive(copy);
            } catch {
                return false;
            } finally {
                GuidWrapper.SyncExt = wasSyncExt;
                VRCFury.RunningFakeUpgrade = wasRunningFakeUpgrade;
                Object.DestroyImmediate(holder);
            }
        }

        /**
         * The VRCFury component keeps its entire body in a [SerializeReference] field, which unity cannot express as
         * a prefab override, so it stays locked in both modes.
         */
        public static bool AllowInstanceEditing(VRCFuryComponent c) {
            return Unlocked && !(c is VRCFury) && IsUpToDate(c);
        }

        /**
         * Actions live in a [SerializeReference] field, and what unity stores for one that was changed on an instance
         * points at the actions of the source by number. Once such an action is deleted from the source, the instance's
         * whole component can no longer be loaded. The same goes for adding, removing or moving an entry that holds
         * actions, so only the other fields of an entry stay editable.
         */
        public static bool LocksEntries(SerializedProperty list) {
            var target = list?.serializedObject.targetObject;
            if (!(target is VRCFuryComponent) || !PrefabUtility.IsPartOfPrefabInstance(target)) return false;
            if (list.propertyPath.EndsWith(".actions")) return true;
            var entries = target.GetType().GetField(list.propertyPath)?.FieldType;
            return entries != null && entries.IsGenericType
                && entries.GetGenericArguments()[0].GetFields().Any(f => f.FieldType == typeof(State));
        }

        public static VisualElement LockActionsOnPrefabInstance(SerializedProperty prop, VisualElement actions) {
            var target = prop.serializedObject.targetObject;
            if (!(target is VRCFuryComponent) || !PrefabUtility.IsPartOfPrefabInstance(target)) return actions;

            actions.SetEnabled(false);
            var container = new VisualElement();
            container.Add(VRCFuryEditorUtils.Info(SpsLocalization.Get("prefabMigration.actionsLocked")));
            container.Add(actions);
            return container;
        }

        public static bool ShouldRenderReadOnlyPreview(VRCFuryComponent c) {
            if (PrefabUtility.IsPartOfPrefabInstance(c)) return !AllowInstanceEditing(c);
            return ShouldSkipAutoUpgrade(c) && !IsUpToDate(c);
        }
    }
}
