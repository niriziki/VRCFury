using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VF.Utils;

namespace VF.Prefabs {
    /**
     * A copy of every file a migration rewrites, kept only while the run is going. A list of copies without its end
     * record means the files on disk are not in a state anyone chose, but putting them back discards whatever was
     * saved since, so after the run is gone that is only done once the user has been asked.
     */
    internal static class PrefabMigrationTemporaryCopy {
        public const string Dir = "Library/SpsNdmf/MigrationTemporaryCopy";
        private const string FilesDir = Dir + "/files";
        private const string ReadyFile = Dir + "/ready";
        private const string DoneFile = Dir + "/done";
        internal const string AskedKey = Dir + "/asked";

        public static bool Pending => File.Exists(ReadyFile) && !File.Exists(DoneFile);

        [InitializeOnLoadMethod]
        private static void OnLoad() {
            if (ShouldAskOnLoad()) EditorApplication.delayCall += () => RecoverInterrupted(ConfirmInEditor);
        }

        internal static bool ShouldAskOnLoad() {
            if (SessionState.GetBool(AskedKey, false)) return false;
            SessionState.SetBool(AskedKey, true);
            return Directory.Exists(Dir);
        }

        /**
         * Each copy has a numbered name, which keeps deep asset paths short. The list of copies is written last and
         * holds the length and hash of each, so a copy that is missing or was changed is found before anything is put
         * back from it. Its last line holds the hash of the lines before it, so a list that is not whole is found too.
         */
        public static void Create(IEnumerable<string> assetPaths) {
            if (Pending) throw new InvalidOperationException("A temporary copy from an earlier migration is still there: " + Dir);
            Discard();
            Directory.CreateDirectory(FilesDir);
            var lines = assetPaths.Distinct().Select((assetPath, i) => {
                var copy = Path.Combine(FilesDir, i.ToString());
                File.Copy(FileUtil.GetPhysicalPath(assetPath), copy);
                return string.Join("\t", i, new FileInfo(copy).Length, Hash(copy), assetPath);
            }).ToList();
            File.WriteAllLines(ReadyFile + ".tmp", lines.Append(Seal(lines)));
            File.Move(ReadyFile + ".tmp", ReadyFile);
        }

        private class Entry {
            public string copy;
            public long length;
            public string hash;
            public string assetPath;
        }

        private static List<Entry> Entries() {
            var lines = File.ReadAllLines(ReadyFile);
            var entryLines = lines.Take(lines.Length - 1).ToList();
            if (lines.LastOrDefault() != Seal(entryLines)) {
                throw new InvalidDataException("The list of the temporary copy is incomplete or was changed: " + ReadyFile);
            }
            var entries = entryLines.Select(line => {
                var parts = line.Split(new[] { '\t' }, 4);
                return new Entry {
                    copy = Path.Combine(FilesDir, parts[0]),
                    length = long.Parse(parts[1]),
                    hash = parts[2],
                    assetPath = parts[3]
                };
            }).ToList();
            if (entries.Select(e => e.copy).Distinct().Count() < entries.Count
                || entries.Select(e => e.assetPath).Distinct().Count() < entries.Count) {
                throw new InvalidDataException("The list of the temporary copy names a file twice: " + ReadyFile);
            }
            return entries;
        }

        private static string Seal(IEnumerable<string> entryLines) {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(string.Join("\n", entryLines)))) {
                return "sealed\t" + Hash(stream);
            }
        }

        private static string Hash(string file) {
            using (var stream = File.OpenRead(file)) return Hash(stream);
        }

        private static string Hash(Stream stream) {
            using (var sha = System.Security.Cryptography.SHA256.Create()) {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            }
        }

        private static bool SameContent(string file, Entry entry) {
            return new FileInfo(file).Length == entry.length && Hash(file) == entry.hash;
        }

        /** A file that cannot be read counts as changed, so that copying over it is still attempted. */
        private static bool Unchanged(string file, Entry entry) {
            try {
                return SameContent(file, entry);
            } catch (Exception) {
                return false;
            }
        }

        internal static List<string> HeldAssetPaths() {
            return Entries().Select(e => e.assetPath).ToList();
        }

        public static bool Restore(SceneSetup[] scenes) {
            List<Entry> entries;
            try {
                entries = Entries();
                var damaged = entries.Where(e => !File.Exists(e.copy) || !SameContent(e.copy, e))
                    .Select(e => e.copy + " (" + e.assetPath + ")")
                    .ToList();
                if (entries.Count == 0 || damaged.Count > 0) {
                    Debug.LogError("The temporary copy is incomplete, so nothing was put back from it. Missing or changed:\n"
                                   + string.Join("\n", damaged));
                    return false;
                }
            } catch (Exception e) {
                Debug.LogException(e);
                return false;
            }

            var held = entries.Select(e => e.assetPath).Where(p => p.EndsWith(".unity")).ToList();
            var unload = held.Where(p => SceneManager.GetSceneByPath(p).isLoaded).ToList();
            var load = held.Where(p => unload.Contains(p) || (scenes != null && scenes.Any(s => s.isLoaded && s.path == p))).ToList();
            var importFailed = false;
            bool allLoaded;
            try {
                allLoaded = PrefabMigrationRun.WithScenesUnloaded(unload, load, () => {
                    var putBack = new List<string>();
                    try {
                        foreach (var entry in entries) {
                            var file = FileUtil.GetPhysicalPath(entry.assetPath);
                            if (!Unchanged(file, entry)) File.Copy(entry.copy, file, true);
                            putBack.Add(entry.assetPath);
                        }
                    } finally {
                        /*
                         * Importing a source also re-imports what depends on it, and unity refuses that for a file it has
                         * not seen change yet, so all of them are handed over in one batch. Files already put back when one
                         * fails are handed over too, or memory would keep migrated objects over them. So are unchanged
                         * files, since memory may hold a migrated object over one.
                         */
                        try {
                            VRCFuryAssetDatabase.WithAssetEditing(() => {
                                foreach (var assetPath in putBack) {
                                    AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                                }
                            });
                        } catch (Exception e) {
                            // Thrown from here, it would hide why the copying failed.
                            Debug.LogException(e);
                            importFailed = true;
                        }
                    }
                }, scenes?.FirstOrDefault(s => s.isActive)?.path);
            } catch (Exception e) {
                Debug.LogException(e);
                return false;
            }
            if (importFailed) return false;
            var different = entries.Where(e => !Unchanged(FileUtil.GetPhysicalPath(e.assetPath), e)).Select(e => e.assetPath).ToList();
            if (different.Count > 0) {
                Debug.LogError("The temporary copy is kept, because these files do not match it after being put back:\n"
                               + string.Join("\n", different));
                return false;
            }
            if (!allLoaded) {
                Debug.LogError("The files were put back, but these scenes could not be loaded again:\n"
                               + string.Join("\n", load.Where(p => !SceneManager.GetSceneByPath(p).isLoaded)));
            }
            TryDiscard();
            return true;
        }

        /**
         * The list goes first, and nothing else is deleted if it cannot be: a list without its end record or its copies
         * would look like an interrupted migration.
         */
        public static void Discard() {
            if (File.Exists(ReadyFile)) File.Delete(ReadyFile);
            if (Directory.Exists(Dir)) Directory.Delete(Dir, true);
        }

        /**
         * For when the files are already where they belong, and a folder left behind changes nothing about that. The end
         * record says so even when the list cannot be deleted.
         */
        public static void TryDiscard() {
            try {
                if (File.Exists(ReadyFile)) File.WriteAllText(DoneFile, "");
            } catch (Exception e) {
                Debug.LogException(e);
            }
            try {
                Discard();
            } catch (Exception e) {
                Debug.LogException(e);
            }
            if (Pending) Debug.LogError(SpsLocalization.Get("prefabMigration.log.leftover", Path.GetFullPath(Dir)));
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
                TryDiscard();
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (PrefabMigration.HasUnsavedWork() || PrefabStageUtility.GetCurrentPrefabStage() != null) {
                var refused = SpsLocalization.Get("prefabMigration.recover.unsaved");
                Debug.LogWarning(refused);
                if (!Application.isBatchMode) {
                    DialogUtils.DisplayDialog(
                        SpsLocalization.Get("prefabMigration.title"),
                        refused,
                        SpsLocalization.Get("prefabMigration.ok")
                    );
                }
                return;
            }
            List<string> held = null;
            try {
                held = HeldAssetPaths();
            } catch (Exception e) {
                // A list that cannot be read is reported like a copy that cannot be put back, and is kept as it is.
                Debug.LogException(e);
            }
            if (held != null && !confirm(held)) return;

            var restored = held != null && Restore(null);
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
