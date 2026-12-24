using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using nadena.dev.ndmf.preview;
using UnityEditor;
using UnityEditor.PackageManager;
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
            if (PrefabInstanceMode.Unlocked) {
                Disable();
                return;
            }
            var ok = DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                SpsLocalization.Get("prefabMigration.mode.confirm"),
                SpsLocalization.Get("prefabMigration.mode.enable"),
                SpsLocalization.Get("prefabMigration.cancel")
            );
            if (ok) PrefabInstanceMode.Unlocked = true;
        }

        private static void Disable() {
            var reason = CannotDisableReason();
            if (reason != null) {
                DialogUtils.DisplayDialog(
                    SpsLocalization.Get("prefabMigration.title"),
                    reason,
                    SpsLocalization.Get("prefabMigration.ok")
                );
                return;
            }
            var ok = DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                SpsLocalization.Get("prefabMigration.mode.disableConfirm"),
                SpsLocalization.Get("prefabMigration.mode.disableOk"),
                SpsLocalization.Get("prefabMigration.cancel")
            );
            if (!ok) return;

            var left = TryDisable();
            if (left == null) return;
            var message = SpsLocalization.Get("prefabMigration.mode.disabled");
            if (left.Count > 0) {
                message = SpsLocalization.Get("prefabMigration.mode.disableRefused", left.Count);
                Debug.LogWarning(message + "\n" + string.Join("\n", left));
            }
            DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                message,
                SpsLocalization.Get("prefabMigration.ok")
            );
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
            var reason = CannotRunReason();
            if (reason != null) {
                DialogUtils.DisplayDialog(
                    SpsLocalization.Get("prefabMigration.title"),
                    reason,
                    SpsLocalization.Get("prefabMigration.ok")
                );
                return;
            }
            if (PrefabMigrationTemporaryCopy.Pending) {
                PrefabMigrationTemporaryCopy.RecoverInterrupted(PrefabMigrationTemporaryCopy.ConfirmInEditor);
                return;
            }
            var ok = DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                SpsLocalization.Get("prefabMigration.run.confirm"),
                SpsLocalization.Get("prefabMigration.run.ok"),
                SpsLocalization.Get("prefabMigration.cancel")
            );
            if (!ok) return;

            var message = Message(MigrateProject(ConfirmPreview));
            if (string.IsNullOrEmpty(message)) return;
            DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                message,
                SpsLocalization.Get("prefabMigration.ok")
            );
        }

        private static bool ConfirmPreview(PrefabMigrationRun.Survey survey) {
            if (survey.items.Count == 0) return true;
            EditorUtility.ClearProgressBar();
            return DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                PreviewText(survey),
                SpsLocalization.Get("prefabMigration.preview.ok"),
                SpsLocalization.Get("prefabMigration.cancel")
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
            if (PrefabUtility.IsPartOfPrefabAsset(c) && PrefabUtility.IsPartOfImmutablePrefab(c)) return container;

            container.Add(VRCFuryEditorUtils.Info(SpsLocalization.Get("prefabMigration.notice")));
            // A put-back closes and reopens scenes, which must not happen inside this button's own click.
            container.Add(new Button(() => EditorApplication.delayCall += Run) { text = SpsLocalization.Get("prefabMigration.notice.button") });
            return container;
        }

        internal static PrefabMigrationRun.Outcome MigrateProject(
            Func<PrefabMigrationRun.Survey, bool> confirm = null,
            Action<PrefabMigrationRun.Stage> probe = null
        ) {
            var reason = CannotRunReason();
            if (reason != null) return new PrefabMigrationRun.Outcome { refused = reason };
            if (PrefabMigrationTemporaryCopy.Pending) {
                return new PrefabMigrationRun.Outcome {
                    refused = SpsLocalization.Get("prefabMigration.log.pending", Path.GetFullPath(PrefabMigrationTemporaryCopy.Dir))
                };
            }

            // What SaveOpenScenes returns cannot be used: NDMF refuses to save its own scene.
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            if (HasUnsavedWork()) {
                return new PrefabMigrationRun.Outcome { refused = SpsLocalization.Get("prefabMigration.result.saveFailed") };
            }
            var before = EditorSceneManager.GetSceneManagerSetup();

            var executing = false;
            PrefabMigrationRun.Outcome executed = null;
            try {
                return WithProjectScenesOpen("progress.title", () => {
                    using (var survey = PrefabMigrationRun.Plan()) {
                        var readOnly = survey.Files()
                            .Where(p => File.GetAttributes(FileUtil.GetPhysicalPath(p)).HasFlag(FileAttributes.ReadOnly))
                            .ToList();
                        if (readOnly.Count > 0) {
                            var refused = SpsLocalization.Get("prefabMigration.result.readOnlyFiles", readOnly.Count);
                            Debug.LogError(refused + "\n" + string.Join("\n", readOnly));
                            return new PrefabMigrationRun.Outcome { refused = refused };
                        }
                        if (survey.blocked.Count > 0) {
                            Debug.LogError(SpsLocalization.Get("prefabMigration.log.blocked")
                                           + "\n" + string.Join("\n", survey.blocked));
                        }
                        if (confirm != null && !confirm(survey)) return new PrefabMigrationRun.Outcome { refused = "" };
                        executing = true;
                        return executed = PrefabMigrationRun.Execute(survey, before, probe);
                    }
                });
            } catch (Exception e) when (!executing) {
                Debug.LogException(e);
                return new PrefabMigrationRun.Outcome { refused = SpsLocalization.Get("prefabMigration.result.notStarted"), error = e };
            } catch (Exception e) when (executed != null) {
                // Cleaning up after the run must not keep the user from hearing whether it completed or was put back.
                Debug.LogException(e);
                return executed;
            }
        }

        /**
         * Asked before anything is put on disk or read back from it, since either would lose this work. NDMF keeps a
         * scene of its own open that it never saves and only marks clean later, from EditorApplication.update.
         */
        internal static bool HasUnsavedWork() {
            return Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                       .Any(s => s.isLoaded && s.isDirty && !NDMFPreviewSceneManager.IsPreviewScene(s))
                   || Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Any(o => EditorUtility.IsDirty(o)
                       && EditorUtility.IsPersistent(o) && AssetDatabase.GetAssetPath(o).EndsWith(".prefab"));
        }

        /** Returns null, and leaves the setting on, when CannotDisableReason refuses. */
        internal static List<string> TryDisable() {
            if (CannotDisableReason() != null) return null;
            var left = WithProjectScenesOpen("mode.progress.title", PrefabMigrationRun.InstanceOverrides);
            if (left.Count == 0) PrefabInstanceMode.Unlocked = false;
            return left;
        }

        /**
         * Every instance in the project has to be visible at once, since an override list can only be read or rebuilt
         * while its component is loaded. Scenes shipped inside read-only packages are skipped: unity refuses to open
         * them with a modal dialog, and nothing in them could be written anyway.
         */
        private static T WithProjectScenesOpen<T>(string title, Func<T> body) {
            var openScenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToList();
            var listed = new HashSet<string>(openScenes.Select(s => s.path));
            var opened = new List<string>();
            try {
                var toOpen = ScenesToOpen(
                    AssetDatabase.FindAssets("t:SceneAsset").Select(AssetDatabase.GUIDToAssetPath),
                    openScenes.Where(s => s.isLoaded).Select(s => s.path),
                    IsWritableScene
                );
                for (var i = 0; i < toOpen.Count; i++) {
                    Progress(title, i / (float)toOpen.Count * 0.3f, "progress.openingScenes", toOpen[i]);
                    EditorSceneManager.OpenScene(toOpen[i], OpenSceneMode.Additive);
                    opened.Add(toOpen[i]);
                }
                Progress(title, 0.3f, "progress.scanning");
                return body();
            } finally {
                try {
                    // By path, since reading the rewritten scenes back or putting the files back reopens scenes under new handles.
                    foreach (var path in opened) {
                        var scene = SceneManager.GetSceneByPath(path);
                        var removeIt = !listed.Contains(path);
                        if (!scene.IsValid() || (!scene.isLoaded && !removeIt)) continue;
                        try {
                            EditorSceneManager.CloseScene(scene, removeIt);
                        } catch (Exception e) {
                            Debug.LogException(e);
                        }
                    }
                    EditorUtility.UnloadUnusedAssetsImmediate();
                } finally {
                    EditorUtility.ClearProgressBar();
                }
            }
        }

        /**
         * Upstream's automatic upgrade works from the files, so an override reverted in memory but not saved would
         * still be lost, and files a migration left half-written could later be put back with old-format overrides.
         */
        internal static string CannotDisableReason() {
            var reason = CannotRunReason();
            if (reason != null) return reason;
            if (PrefabMigrationTemporaryCopy.Pending) return SpsLocalization.Get("prefabMigration.mode.pending");
            return HasUnsavedWork() ? SpsLocalization.Get("prefabMigration.mode.unsaved") : null;
        }

        internal static string CannotRunReason() {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return SpsLocalization.Get("prefabMigration.result.playMode");
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return SpsLocalization.Get("prefabMigration.result.prefabStage");
            if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path))) {
                return SpsLocalization.Get("prefabMigration.result.unsavedScene");
            }
            return null;
        }

        internal static bool IsWritableScene(string path) {
            if (path.StartsWith("Assets/")) return true;
            var source = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path)?.source;
            return source == PackageSource.Embedded || source == PackageSource.Local;
        }

        internal static List<string> ScenesToOpen(IEnumerable<string> projectScenes, IEnumerable<string> loadedScenes, Func<string, bool> writable) {
            var loaded = new HashSet<string>(loadedScenes);
            return projectScenes.Distinct().Where(p => !loaded.Contains(p) && writable(p)).ToList();
        }

        internal static string PreviewText(PrefabMigrationRun.Survey survey) {
            var files = survey.Files();
            var text = SpsLocalization.Get(
                "prefabMigration.preview",
                files.Count(f => f.EndsWith(".prefab")),
                files.Count(f => f.EndsWith(".unity")),
                survey.Migrating);
            if (survey.leftOut > 0) text += "\n\n" + SpsLocalization.Get("prefabMigration.preview.blocked", survey.leftOut);
            return text;
        }

        internal static string Message(PrefabMigrationRun.Outcome outcome) {
            if (outcome.refused != null) return outcome.refused.Length == 0 ? null : outcome.refused;
            if (!outcome.completed) {
                return outcome.restored
                    ? SpsLocalization.Get("prefabMigration.result.rolledBack")
                    : SpsLocalization.Get("prefabMigration.restoreFailed", Path.GetFullPath(PrefabMigrationTemporaryCopy.Dir));
            }
            if (outcome.written == 0 && outcome.blocked.Count == 0 && outcome.skipped.Count == 0) {
                return SpsLocalization.Get("prefabMigration.result.upToDate") + BrokenNote(outcome.broken);
            }
            if (outcome.written == 0 && outcome.blocked.Count > 0) {
                return SpsLocalization.Get("prefabMigration.result.aborted", outcome.blocked.Count)
                       + SkippedNote(outcome.skipped) + BrokenNote(outcome.broken);
            }

            var done = SpsLocalization.Get("prefabMigration.result.done", outcome.written);
            if (outcome.leftOut > 0) {
                done += "\n\n" + SpsLocalization.Get("prefabMigration.result.blocked", outcome.leftOut);
            }
            return done + SkippedNote(outcome.skipped) + BrokenNote(outcome.broken);
        }

        private static string SkippedNote(List<string> skipped) {
            if (skipped.Count == 0) return "";
            Debug.LogWarning(SpsLocalization.Get("prefabMigration.log.skipped") + "\n" + string.Join("\n", skipped));
            return "\n\n" + SpsLocalization.Get("prefabMigration.result.skipped", skipped.Count);
        }

        internal static void Progress(float fraction, string key, params object[] args) {
            Progress("progress.title", fraction, key, args);
        }

        private static void Progress(string title, float fraction, string key, params object[] args) {
            EditorUtility.DisplayProgressBar(
                SpsLocalization.Get("prefabMigration." + title),
                SpsLocalization.Get("prefabMigration." + key, args),
                fraction
            );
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
