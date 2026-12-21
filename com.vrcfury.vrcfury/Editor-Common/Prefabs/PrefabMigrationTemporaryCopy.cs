using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VF.Utils;

namespace VF.Prefabs {
    /**
     * A copy of every file a migration rewrites, kept only while the run is going. A copy that is still there at the
     * next editor load means the files on disk are not in a state anyone chose, but putting it back discards whatever
     * was saved since, so that is only done after the user has been asked.
     */
    internal static class PrefabMigrationTemporaryCopy {
        public const string Dir = "Library/SpsNdmf/MigrationTemporaryCopy";
        private const string FilesDir = Dir + "/files";
        private const string ReadyFile = Dir + "/ready";
        internal const string AskedKey = Dir + "/asked";

        public static bool Pending => File.Exists(ReadyFile);

        [InitializeOnLoadMethod]
        private static void OnLoad() {
            if (ShouldAskOnLoad()) EditorApplication.delayCall += () => RecoverInterrupted(ConfirmInEditor);
        }

        internal static bool ShouldAskOnLoad() {
            if (SessionState.GetBool(AskedKey, false)) return false;
            SessionState.SetBool(AskedKey, true);
            return Directory.Exists(Dir);
        }

        public static void Create(IEnumerable<string> assetPaths) {
            if (Pending) throw new InvalidOperationException("A temporary copy from an earlier migration is still there: " + Dir);
            Discard();
            foreach (var assetPath in assetPaths.Distinct()) {
                var copy = Path.Combine(FilesDir, assetPath);
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                File.Copy(FileUtil.GetPhysicalPath(assetPath), copy);
            }
            File.WriteAllText(ReadyFile, "");
        }

        internal static List<string> HeldAssetPaths() {
            var prefix = Path.GetFullPath(FilesDir).Length + 1;
            return Directory.GetFiles(FilesDir, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetFullPath(file).Substring(prefix).Replace('\\', '/'))
                .ToList();
        }

        public static bool Restore(SceneSetup[] scenes) {
            var switched = false;
            try {
                if (scenes == null) {
                    var current = EditorSceneManager.GetSceneManagerSetup();
                    if (current.Length > 0 && current.All(s => !string.IsNullOrEmpty(s.path))) scenes = current;
                }
                if (scenes != null) {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    switched = true;
                }

                var assetPaths = HeldAssetPaths();
                foreach (var assetPath in assetPaths) {
                    File.Copy(Path.Combine(FilesDir, assetPath), FileUtil.GetPhysicalPath(assetPath), true);
                }
                /*
                 * Importing a source also re-imports what depends on it, and unity refuses that for a file it has not
                 * seen change yet, so all of them are handed over in one batch.
                 */
                VRCFuryAssetDatabase.WithAssetEditing(() => {
                    foreach (var assetPath in assetPaths) {
                        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    }
                });

                TryDiscard();
                return true;
            } catch (Exception e) {
                Debug.LogException(e);
                return false;
            } finally {
                if (switched) {
                    try {
                        EditorSceneManager.RestoreSceneManagerSetup(scenes);
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
            }
        }

        /** Once the folder is only partly deleted, the copy can no longer be put back, so it must stop counting as one. */
        public static void Discard() {
            if (File.Exists(ReadyFile)) File.Delete(ReadyFile);
            if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        }

        /** For when the files are already where they belong, and a folder left behind changes nothing about that. */
        public static void TryDiscard() {
            try {
                Discard();
            } catch (Exception e) {
                Debug.LogException(e);
            }
        }

        internal static bool ConfirmInEditor(IReadOnlyList<string> files) {
            if (Application.isBatchMode) {
                Debug.LogError(SpsLocalization.Get("prefabMigration.log.pending", Path.GetFullPath(Dir)));
                return false;
            }
            Debug.Log(SpsLocalization.Get("prefabMigration.log.pendingFiles") + "\n" + string.Join("\n", files));
            return DialogUtils.DisplayDialog(
                SpsLocalization.Get("prefabMigration.title"),
                SpsLocalization.Get("prefabMigration.recover.confirm", files.Count, Path.GetFullPath(Dir)),
                SpsLocalization.Get("prefabMigration.recover.ok"),
                SpsLocalization.Get("prefabMigration.recover.later")
            );
        }

        internal static void RecoverInterrupted(Func<IReadOnlyList<string>, bool> confirm) {
            if (!Directory.Exists(Dir)) return;
            if (!Pending) {
                Discard();
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Any(s => s.isLoaded && s.isDirty)
                || PrefabStageUtility.GetCurrentPrefabStage() != null
                || HeldAssetPaths().Where(p => !p.EndsWith(".unity"))
                    .Any(p => AssetDatabase.LoadAllAssetsAtPath(p).Any(EditorUtility.IsDirty))) {
                var dirty = SpsLocalization.Get("prefabMigration.recover.dirtyScenes");
                Debug.LogWarning(dirty);
                if (!Application.isBatchMode) {
                    DialogUtils.DisplayDialog(
                        SpsLocalization.Get("prefabMigration.title"),
                        dirty,
                        SpsLocalization.Get("prefabMigration.ok")
                    );
                }
                return;
            }
            if (!confirm(HeldAssetPaths())) return;

            var restored = Restore(null);
            var message = restored
                ? SpsLocalization.Get("prefabMigration.recovered")
                : SpsLocalization.Get("prefabMigration.restoreFailed", Path.GetFullPath(Dir));
            if (restored) Debug.Log(message);
            else Debug.LogError(message);
            if (!Application.isBatchMode) {
                DialogUtils.DisplayDialog(
                    SpsLocalization.Get("prefabMigration.title"),
                    message,
                    SpsLocalization.Get("prefabMigration.ok")
                );
            }
        }
    }
}
