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
using VF.Utils;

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

        internal static void Progress(float fraction, string key, params object[] args) {
            EditorUtility.DisplayProgressBar(
                SpsLocalization.Get("prefabMigration.progress.title"),
                SpsLocalization.Get("prefabMigration." + key, args),
                fraction
            );
        }

        private static string Migrate() {
            Progress(0.3f, "progress.scanning");
            try {
                using (var survey = PrefabMigrationRun.Plan()) {
                    if (survey.items.Count == 0 && survey.blocked.Count == 0 && survey.skipped.Count == 0) {
                        return SpsLocalization.Get("prefabMigration.result.upToDate") + BrokenNote(survey.broken);
                    }

                    if (survey.items.Count == 0 && survey.blocked.Count > 0) {
                        Debug.LogError(SpsLocalization.Get("prefabMigration.log.aborted")
                                       + "\n" + string.Join("\n", survey.blocked));
                        return SpsLocalization.Get("prefabMigration.result.aborted", survey.blocked.Count);
                    }

                    PrefabMigrationRun.Write(survey);

                    var done = SpsLocalization.Get("prefabMigration.result.done", survey.items.Count);
                    if (survey.blocked.Count > 0) {
                        var blocked = SpsLocalization.Get("prefabMigration.result.blocked", survey.leftOut);
                        Debug.LogError(SpsLocalization.Get("prefabMigration.log.blocked")
                                       + "\n" + string.Join("\n", survey.blocked));
                        done += "\n\n" + blocked;
                    }
                    if (survey.skipped.Count > 0) {
                        Debug.LogWarning(SpsLocalization.Get("prefabMigration.log.skipped")
                                         + "\n" + string.Join("\n", survey.skipped));
                        done += "\n\n" + SpsLocalization.Get("prefabMigration.result.skipped", survey.skipped.Count);
                    }
                    return done + BrokenNote(survey.broken);
                }
            } finally {
                EditorUtility.ClearProgressBar();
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
    }
}
