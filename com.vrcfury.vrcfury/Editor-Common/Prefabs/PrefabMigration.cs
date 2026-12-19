using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VF.Component;
using VF.Inspector;
using VF.Upgradeable;
using VF.Utils;
using Object = UnityEngine.Object;

namespace VF.Prefabs {
    /**
     * Migrates every VRCFury component in the project to the current schema in one pass.
     *
     * A prefab instance carries a list of overrides written against the schema its source prefab had at the time.
     * Migrating the source alone leaves those overrides pointing at fields the migration emptied or stopped reading,
     * so the instance silently loses settings. Instead, each instance's post-migration state is computed from its own
     * effective (post-override) values, and its override list is rebuilt from scratch against the migrated source.
     */
    internal static class PrefabMigration {
        private const string modeMenu = "Tools/VRCFury/SPS/Allow Editing on Prefab Instances";
        private const string runMenu = "Tools/VRCFury/SPS/Migrate Project Data";

        [MenuItem(modeMenu, priority = 1330)]
        private static void ToggleMode() {
            if (!PrefabInstanceMode.Unlocked) {
                var ok = DialogUtils.DisplayDialog(
                    SpsLocalization.Get("prefabMigration.title"),
                    SpsLocalization.Get("prefabMigration.mode.confirm"),
                    SpsLocalization.Get("prefabMigration.mode.enable"),
                    SpsLocalization.Get("prefabMigration.cancel")
                );
                if (!ok) return;
            }
            PrefabInstanceMode.Unlocked = !PrefabInstanceMode.Unlocked;
        }

        [MenuItem(modeMenu, true)]
        private static bool ValidateMode() {
            UnityEditor.Menu.SetChecked(modeMenu, PrefabInstanceMode.Unlocked);
            return true;
        }

        [MenuItem(runMenu, true)]
        private static bool ValidateRun() {
            return PrefabInstanceMode.Unlocked;
        }

        [MenuItem(runMenu, priority = 1331)]
        public static void Run() {
            var ok = DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                SpsLocalization.Get("prefabMigration.run.confirm"),
                SpsLocalization.Get("prefabMigration.run.ok"),
                SpsLocalization.Get("prefabMigration.cancel")
            );
            if (!ok) return;

            DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                WithProjectScenesOpen(Migrate),
                SpsLocalization.Get("prefabMigration.ok")
            );
        }

        /**
         * Without this the migration is only reachable from a menu, so a locked component gives no hint that anything
         * can be done about it.
         */
        public static VisualElement CreateInspectorNotice(VRCFuryComponent c) {
            var container = new VisualElement();
            if (!PrefabInstanceMode.ShouldSkipAutoUpgrade(c)) return container;
            if (PrefabInstanceMode.IsUpToDate(c)) return container;

            container.Add(VRCFuryEditorUtils.Info(SpsLocalization.Get("prefabMigration.notice")));
            container.Add(new Button(Run) { text = SpsLocalization.Get("prefabMigration.notice.button") });
            return container;
        }

        /**
         * Every instance in the project has to be visible at once, since an override list can only be rebuilt while
         * its component is loaded. Scenes shipped inside read-only packages are skipped: unity refuses to open them
         * with a modal dialog, and nothing in them could be written anyway.
         */
        private static string WithProjectScenesOpen(Func<string> fn) {
            var openScenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToList();
            if (openScenes.Any(s => string.IsNullOrEmpty(s.path))) {
                return SpsLocalization.Get("prefabMigration.result.unsavedScene");
            }

            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            var alreadyOpen = new HashSet<string>(openScenes.Where(s => s.isLoaded).Select(s => s.path));
            var listed = new HashSet<string>(openScenes.Select(s => s.path));
            var unload = new List<Scene>();
            var remove = new List<Scene>();
            try {
                var toOpen = AssetDatabase.FindAssets("t:SceneAsset")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.StartsWith("Assets/"))
                    .Distinct()
                    .Where(p => !alreadyOpen.Contains(p))
                    .ToList();
                for (var i = 0; i < toOpen.Count; i++) {
                    Progress(i / (float)toOpen.Count * 0.3f, "progress.openingScenes", toOpen[i]);
                    var scene = EditorSceneManager.OpenScene(toOpen[i], OpenSceneMode.Additive);
                    (listed.Contains(toOpen[i]) ? unload : remove).Add(scene);
                }

                var result = fn();

                Progress(1, "progress.saving");
                VRCFuryAssetDatabase.WithAssetEditing(() => {
                    EditorSceneManager.SaveOpenScenes();
                    AssetDatabase.SaveAssets();
                });
                return result;
            } finally {
                foreach (var scene in unload) EditorSceneManager.CloseScene(scene, false);
                foreach (var scene in remove) EditorSceneManager.CloseScene(scene, true);
                EditorUtility.UnloadUnusedAssetsImmediate();
                EditorUtility.ClearProgressBar();
            }
        }

        private class Plan {
            public VRCFuryComponent target;
            public VRCFuryComponent upgraded;
            public GameObject scratch;
            public bool isInstance;
        }

        private static void Progress(float fraction, string key, params object[] args) {
            EditorUtility.DisplayProgressBar(
                SpsLocalization.Get("prefabMigration.progress.title"),
                SpsLocalization.Get("prefabMigration." + key, args),
                fraction
            );
        }

        private static string Migrate() {
            Progress(0.3f, "progress.scanning");
            var all = BulkUpgradeUtils.FindAll<VRCFuryComponent>().Where(c => c != null).ToList();
            var broken = all.Where(c => c.IsBroken()).Select(Describe).ToList();
            var targets = all.Where(c => !c.IsBroken() && !PrefabInstanceMode.IsUpToDate(c)).ToList();
            if (targets.Count == 0) {
                return SpsLocalization.Get("prefabMigration.result.upToDate") + BrokenNote(broken);
            }

            var plans = new List<Plan>();
            var blocked = new List<string>();
            var skipped = new List<string>();
            try {
                foreach (var target in targets) {
                    Progress(0.4f + plans.Count / (float)targets.Count * 0.3f, "progress.planning");
                    /*
                     * Nothing can be written to a read-only package, but its instances still can be, and they are
                     * what the user actually works with. Leaving the source behind means an instance ends up holding
                     * the whole migration as overrides, which is worse than inheriting it but better than a project
                     * that can never be migrated at all.
                     */
                    if (PrefabUtility.IsPartOfPrefabAsset(target) && PrefabUtility.IsPartOfImmutablePrefab(target)) {
                        skipped.Add(Describe(target));
                        continue;
                    }
                    GameObject scratch = null;
                    VRCFuryComponent upgraded = null;
                    try {
                        upgraded = VRCFuryComponentEditor.CreateUpgradedClone(target, out scratch);
                    } catch (Exception e) {
                        blocked.Add($"{Describe(target)}: " + SpsLocalization.Get("prefabMigration.blocked.failed", e.Message));
                        continue;
                    }
                    plans.Add(new Plan {
                        target = target,
                        upgraded = upgraded,
                        scratch = scratch,
                        isInstance = PrefabUtility.IsPartOfPrefabInstance(target)
                    });
                }

                var planByTarget = new Dictionary<VRCFuryComponent, Plan>();
                foreach (var plan in plans) planByTarget[plan.target] = plan;

                foreach (var plan in plans.Where(p => p.isInstance)) {
                    if (plan.upgraded == null || plan.scratch.GetComponents<VRCFuryComponent>().Length != 1) {
                        blocked.Add($"{Describe(plan.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.componentCount"));
                        continue;
                    }
                    var source = GetSource(plan.target);
                    if (source == null) continue;
                    var sourceState = planByTarget.TryGetValue(source, out var sourcePlan)
                        ? (Object)sourcePlan.upgraded
                        : source;
                    if (sourceState == null) continue;
                    if (ManagedReferencesDiffer(plan.upgraded, sourceState)) {
                        blocked.Add($"{Describe(plan.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.managedReference"));
                    }
                }

                if (blocked.Count > 0) {
                    Debug.LogError(SpsLocalization.Get("prefabMigration.log.aborted")
                                   + "\n" + string.Join("\n", blocked));
                    return SpsLocalization.Get("prefabMigration.result.aborted", blocked.Count);
                }

                var written = 0;
                foreach (var plan in plans.OrderBy(p => SourceDepth(p.target))) {
                    Progress(0.7f + written++ / (float)plans.Count * 0.3f, "progress.writing");
                    if (plan.isInstance) {
                        UnitySerializationUtils.CloneSerializable(plan.upgraded, plan.target);
                    } else {
                        IUpgradeableUtility.UpgradeRecursive(plan.target);
                    }
                    if (plan.target != null) plan.target.Dirty();
                    if (plan.isInstance && plan.target != null) DropActionOverrides(plan.target);
                }

                var done = SpsLocalization.Get("prefabMigration.result.done", plans.Count);
                if (skipped.Count > 0) {
                    Debug.LogWarning(SpsLocalization.Get("prefabMigration.log.skipped")
                                     + "\n" + string.Join("\n", skipped));
                    done += "\n\n" + SpsLocalization.Get("prefabMigration.result.skipped", skipped.Count);
                }
                return done + BrokenNote(broken);
            } finally {
                foreach (var plan in plans) {
                    if (plan.scratch != null) Object.DestroyImmediate(plan.scratch);
                }
                EditorUtility.ClearProgressBar();
            }
        }

        /**
         * Copying a component onto an instance re-creates its actions, and unity then records every field of each one
         * as an override, which cuts the instance off from later edits to the action in its source.
         */
        private static void DropActionOverrides(VRCFuryComponent instance) {
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(instance);
            var source = GetSource(instance);
            var all = PrefabUtility.GetPropertyModifications(root);
            if (root == null || source == null || all == null) return;
            using (var so = new SerializedObject(instance)) {
                var kept = all.Where(m => m.target != source
                                          || !(m.propertyPath.StartsWith("managedReferences[")
                                               || so.FindProperty(m.propertyPath)?.propertyType
                                               == SerializedPropertyType.ManagedReference))
                    .ToArray();
                if (kept.Length != all.Length) PrefabUtility.SetPropertyModifications(root, kept);
            }
        }

        /**
         * A component that failed to load cannot be migrated and cannot be repaired from here either, but it would
         * otherwise vanish from the report as if it had been handled.
         */
        private static string BrokenNote(List<string> broken) {
            if (broken.Count == 0) return "";
            Debug.LogWarning(SpsLocalization.Get("prefabMigration.log.broken") + "\n" + string.Join("\n", broken));
            return "\n\n" + SpsLocalization.Get("prefabMigration.result.broken", broken.Count);
        }

        /**
         * A prefab override is recorded against the instance's immediate source, so every source has to be migrated
         * before anything that inherits from it.
         */
        private static int SourceDepth(Object o) {
            var depth = 0;
            for (var i = GetSource(o); i != null; i = GetSource(i)) depth++;
            return depth;
        }

        private static T GetSource<T>(T o) where T : Object {
            try {
                return PrefabUtility.GetCorrespondingObjectFromSource(o);
            } catch (Exception) {
                return null;
            }
        }

        /**
         * Unity has no way to express a [SerializeReference] value as a prefab override, so if the instance and its
         * source do not agree on one after migrating, the instance's version cannot be stored anywhere.
         */
        private static bool ManagedReferencesDiffer(Object a, Object b) {
            var soA = new SerializedObject(a);
            var soB = new SerializedObject(b);
            var pathsA = ManagedReferencePaths(soA);
            var pathsB = ManagedReferencePaths(soB);
            if (!pathsA.SetEquals(pathsB)) return true;
            return pathsA.Any(path => ValueDiffers(soA.FindProperty(path), soB.FindProperty(path)));
        }

        /**
         * An action that points at another object of the same prefab holds the instance's copy of that object on
         * the instance and the asset's on the source. That is the same value, and unity stores no override for it.
         */
        private static bool ValueDiffers(SerializedProperty instance, SerializedProperty source) {
            if (SerializedProperty.DataEquals(instance, source)) return false;
            if (instance.propertyType == SerializedPropertyType.ObjectReference) {
                var target = instance.objectReferenceValue;
                return target == null || GetSource(target) != source.objectReferenceValue;
            }
            if (instance.propertyType == SerializedPropertyType.ManagedReference
                && instance.managedReferenceFullTypename != source.managedReferenceFullTypename) return true;
            // Whatever differs inside a compound value is found again on one of its own paths.
            return instance.propertyType == SerializedPropertyType.String || !instance.hasChildren;
        }

        /**
         * Collected per object rather than compared side by side, because the two differ freely outside the managed
         * references -- an instance is allowed to override the length of an ordinary list, and walking both in
         * lockstep would read that as a mismatch.
         */
        private static HashSet<string> ManagedReferencePaths(SerializedObject so) {
            var paths = new HashSet<string>();
            var it = so.GetIterator();
            var managedRefDepth = -1;
            var enterChildren = true;
            while (it.Next(enterChildren)) {
                enterChildren = it.propertyType != SerializedPropertyType.String
                                && it.propertyType != SerializedPropertyType.ObjectReference;
                if (managedRefDepth >= 0 && it.depth <= managedRefDepth) managedRefDepth = -1;
                if (it.propertyType == SerializedPropertyType.ManagedReference && managedRefDepth < 0) {
                    managedRefDepth = it.depth;
                }
                if (managedRefDepth >= 0) paths.Add(it.propertyPath);
            }
            return paths;
        }

        private static string Describe(VRCFuryComponent c) {
            var path = AssetDatabase.GetAssetPath(c);
            if (string.IsNullOrEmpty(path)) path = c.gameObject.scene.path;
            return $"{c.GetType().Name} on {c.owner().GetPath()} ({path})";
        }
    }
}
