using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VF.Component;
using VF.Prefabs;
using Fixtures = VF.Tests.PrefabMigrationFixtureTest;

namespace VF.Tests {
    /**
     * Runs the whole-project migration on the released fixtures after making one part of the project impossible to
     * migrate, and checks that only that part is left out. Like PrefabMigrationFixtureTest, it rewrites the project it
     * runs in, so it only runs in the verification project.
     */
    [Category("VRCFury")]
    public class PrefabMigrationSafetyTest {
        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ABlockedInstanceKeepsItsWholeGroupOut(string version) {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");

            var logs = new List<string>();
            Application.LogCallback collect = (message, trace, type) => logs.Add(message);
            Application.logMessageReceived += collect;
            // The migration loads every asset of the project, and unity reports each broken one it meets.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                var dir = Fixtures.CopyFixtures(version);
                var mainPath = dir + "/main.unity";
                var listedPath = dir + "/listed.unity";
                var prefabPaths = Fixtures.PrefabPaths(dir);
                var sourcePath = dir + "/A.prefab";

                Fixtures.Reload(mainPath, listedPath, prefabPaths);
                var sockets = SceneManager.GetSceneByPath(mainPath).GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<VRCFuryHapticSocket>(true))
                    .ToList();
                var aSocket = sockets.First(s => PrefabUtility.GetCorrespondingObjectFromSource(s) == Socket(sourcePath));
                var aPlug = PrefabUtility.GetOutermostPrefabInstanceRoot(aSocket).GetComponentInChildren<VRCFuryHapticPlug>(true);
                var variantSocket = sockets.First(s =>
                    AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(s)) == dir + "/A Variant.prefab");
                var looseSocket = sockets.First(s => s.gameObject.name == "Loose");
                var groupKey = PrefabMigrationRun.MigrationGroupKey(aSocket);
                Assert.That(PrefabMigrationRun.MigrationGroupKey(aPlug), Is.EqualTo(groupKey), "a plug and a socket of one prefab asset");
                Assert.That(PrefabMigrationRun.MigrationGroupKey(variantSocket), Is.EqualTo(groupKey), "a prefab variant of the prefab asset");
                Assert.That(PrefabMigrationRun.MigrationGroupKey(looseSocket), Is.Not.EqualTo(groupKey), "a socket outside any prefab asset");

                if (Fixtures.Components(prefabPaths).All(c => PrefabInstanceMode.IsUpToDate(c.component))) {
                    Assert.Ignore("nothing to migrate");
                }

                var instance = SceneManager.GetSceneByPath(mainPath).GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<VRCFuryHapticSocket>(true))
                    .First(s => PrefabUtility.GetCorrespondingObjectFromSource(s) == Socket(sourcePath));
                var instanceName = PrefabUtility.GetOutermostPrefabInstanceRoot(instance).name;
                using (var so = new SerializedObject(instance)) {
                    var prop = so.FindProperty(Fixtures.FirstActionTarget);
                    if (prop == null) Assert.Ignore("The prefab's socket has no action");
                    var current = prop.objectReferenceValue as GameObject;
                    prop.objectReferenceValue = PrefabUtility.GetOutermostPrefabInstanceRoot(instance)
                        .GetComponentsInChildren<Transform>(true)
                        .Select(t => t.gameObject)
                        .First(go => go != current);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorSceneManager.SaveScene(instance.gameObject.scene);

                Fixtures.Reload(mainPath, listedPath, prefabPaths);
                var before = WithOriginalSource(prefabPaths, sourcePath).ToDictionary(c => c.key, c => Fixtures.Describe(c.component));
                var hashes = Fixtures.Hashes(dir);

                var result = Fixtures.MigrateWholeProject();

                Fixtures.Reload(mainPath, listedPath, prefabPaths);
                var after = WithOriginalSource(prefabPaths, sourcePath).ToList();
                var hashesAfter = Fixtures.Hashes(dir);
                var reason = SpsLocalization.Get("prefabMigration.blocked.managedReference");
                var loose = SceneManager.GetSceneByPath(mainPath).GetRootGameObjects()
                    .First(go => go.name == "Loose")
                    .GetComponent<VRCFuryHapticSocket>();

                Assert.That(
                    logs.SelectMany(l => l.Split('\n')).Any(line => line.Contains(instanceName + "/") && line.Contains(reason)),
                    "the instance was not refused for its action\n" + string.Join("\n", logs.Where(l => l.Contains(reason))));
                Assert.That(before, Is.Not.Empty);
                Assert.That(
                    prefabPaths.Select(Path.GetFileName).Where(file => hashesAfter[file] != hashes[file]),
                    Is.Empty, "prefab files changed");
                Assert.That(after.Select(c => c.key), Is.EquivalentTo(before.Keys));
                Assert.That(
                    after.Where(c => before.TryGetValue(c.key, out var was) && Fixtures.Describe(c.component) != was)
                        .Select(c => c.key),
                    Is.Empty, "values changed");
                Assert.That(
                    after.Where(c => PrefabInstanceMode.IsUpToDate(c.component)).Select(c => c.key),
                    Is.Empty, "components of the migration group marked up to date");
                Assert.That(PrefabInstanceMode.IsUpToDate(loose), Is.True, "the socket outside the migration group was not migrated\n" + result);
                Assert.That(result, Does.Contain(SpsLocalization.Get("prefabMigration.result.blocked", before.Count)));
            } finally {
                Fixtures.SetUnlocked(wasUnlocked);
                Application.logMessageReceived -= collect;
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AFailureWhileWritingLeavesEveryFileAsItWas(string version) {
            using (var work = Prepare(version)) {
                var values = Values(work);

                PrefabMigrationRun.Outcome outcome = null;
                var importErrors = ImportErrors(() => outcome = PrefabMigration.MigrateProject(probe: FailAt(PrefabMigrationRun.Stage.Written)));

                AssertPutBack(work, outcome, values, importErrors);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AFailureAfterSavingPutsEveryFileBack(string version) {
            using (var work = Prepare(version)) {
                var values = Values(work);

                PrefabMigrationRun.Outcome outcome = null;
                var importErrors = ImportErrors(() => outcome = PrefabMigration.MigrateProject(probe: FailAt(PrefabMigrationRun.Stage.Saved)));

                AssertPutBack(work, outcome, values, importErrors);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AFailureBeforeWritingLeavesEveryFileAsItWas(string version) {
            using (var work = Prepare(version)) {
                var setup = EditorSceneManager.GetSceneManagerSetup();
                PrefabMigrationRun.Outcome outcome = null;

                using (new FileStream(Path.Combine(work.dir, "Outer Variant.prefab"), FileMode.Open, FileAccess.Read, FileShare.None)) {
                    Assert.DoesNotThrow(() => outcome = PrefabMigration.MigrateProject());
                }

                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.restored, Is.True);
                Assert.That(outcome.error, Is.Not.Null);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
                Assert.That(
                    EditorSceneManager.GetSceneManagerSetup().Select(s => (s.path, s.isLoaded, s.isActive)),
                    Is.EqualTo(setup.Select(s => (s.path, s.isLoaded, s.isActive))));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AWriteThatDidNotReachTheFileIsCaughtAndUndone(string version) {
            using (var work = Prepare(version)) {
                const string variant = "A Variant.prefab";
                var variantWritten = false;

                PrefabMigrationRun.Outcome outcome = null;
                var importErrors = ImportErrors(() => outcome = PrefabMigration.MigrateProject(probe: stage => {
                    if (stage != PrefabMigrationRun.Stage.Saved) return;
                    variantWritten = Fixtures.Hashes(work.dir)[variant] != work.original[variant];
                    File.Copy(Path.Combine(Fixtures.FixtureRoot(), version, variant), Path.Combine(work.dir, variant), true);
                }));

                Assert.That(importErrors, Is.Empty, "imports refused while the files were put back");
                Assert.That(variantWritten, Is.True, "the migration did not write the prefab variant");
                Assert.That(outcome.mismatched, Is.Not.Empty, outcome.error?.ToString());
                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.restored, Is.True);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AVersionThatDidNotReachTheFileIsCaughtAndUndone(string version) {
            using (var work = Prepare(version)) {
                var file = Path.Combine(work.dir, "A.prefab");
                var migrated = AssetDatabase.LoadAllAssetsAtPath(work.dir + "/A.prefab").OfType<VRCFuryComponent>()
                    .FirstOrDefault(c => !PrefabInstanceMode.IsUpToDate(c));
                if (migrated == null) Assert.Ignore("nothing to migrate in A.prefab");
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(migrated, out _, out long fileId);
                string rewritten = null;

                PrefabMigrationRun.Outcome outcome = null;
                var importErrors = ImportErrors(() => outcome = PrefabMigration.MigrateProject(probe: stage => {
                    if (stage != PrefabMigrationRun.Stage.Saved) return;
                    var line = new System.Text.RegularExpressions.Regex(@"(&" + fileId + @"\n.*\n(?:  .*\n)*?)  version: (\d+)\n");
                    var text = File.ReadAllText(file);
                    var match = line.Match(text);
                    if (!match.Success) return;
                    rewritten = "version " + match.Groups[2].Value + " of &" + fileId;
                    File.WriteAllText(file, line.Replace(text, "${1}  version: " + (int.Parse(match.Groups[2].Value) - 1) + "\n", 1));
                }));

                Assert.That(rewritten, Is.Not.Null, "no version line for the migrated component in the saved file");
                Assert.That(importErrors, Is.Empty, "imports refused while the files were put back");
                Assert.That(outcome.mismatched, Is.Not.Empty, rewritten + "\n" + outcome.error);
                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.restored, Is.True);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ATemporaryCopyThatCannotBeDeletedDoesNotUndoACompletedRun(string version) {
            using (var work = Prepare(version)) {
                FileStream held = null;
                try {
                    PrefabMigrationRun.Outcome outcome = null;
                    Assert.DoesNotThrow(() => outcome = PrefabMigration.MigrateProject(probe: stage => {
                        if (stage != PrefabMigrationRun.Stage.Saved) return;
                        var copy = Directory.GetFiles(PrefabMigrationTemporaryCopy.Dir + "/files", "*", SearchOption.AllDirectories).First();
                        held = new FileStream(copy, FileMode.Open, FileAccess.Read, FileShare.None);
                    }));

                    Assert.That(held, Is.Not.Null, "no file of the temporary copy was held open");
                    Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                    Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                } finally {
                    held?.Dispose();
                    if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) Directory.Delete(PrefabMigrationTemporaryCopy.Dir, true);
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ALockedTemporaryCopyFolderDoesNotEscapeAsAnException(string version) {
            using (var work = Prepare(version)) {
                var locked = Path.Combine(PrefabMigrationTemporaryCopy.Dir, "locked");
                Directory.CreateDirectory(PrefabMigrationTemporaryCopy.Dir);
                File.WriteAllText(locked, "");
                var held = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None);
                try {
                    PrefabMigrationRun.Outcome outcome = null;
                    Assert.DoesNotThrow(() => outcome = PrefabMigration.MigrateProject());

                    Assert.That(outcome.completed, Is.False);
                    Assert.That(outcome.restored, Is.True);
                    Assert.That(outcome.error, Is.Not.Null);
                    Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                    Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                } finally {
                    held.Dispose();
                    if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) Directory.Delete(PrefabMigrationTemporaryCopy.Dir, true);
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ATemporaryCopyThatCannotBeDeletedDoesNotTurnAPutBackIntoAFailure(string version) {
            using (var work = Prepare(version)) {
                FileStream held = null;
                try {
                    PrefabMigrationRun.Outcome outcome = null;
                    Assert.DoesNotThrow(() => outcome = PrefabMigration.MigrateProject(probe: stage => {
                        if (stage != PrefabMigrationRun.Stage.Saved) return;
                        var copy = Directory.GetFiles(PrefabMigrationTemporaryCopy.Dir + "/files", "*", SearchOption.AllDirectories).First();
                        held = new FileStream(copy, FileMode.Open, FileAccess.Read, FileShare.Read);
                        throw new System.Exception("failure injected at " + stage);
                    }));

                    Assert.That(held, Is.Not.Null, "no file of the temporary copy was held open");
                    Assert.That(outcome.restored, Is.True, outcome.error?.ToString());
                    Assert.That(outcome.completed, Is.False);
                    Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                    Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                } finally {
                    held?.Dispose();
                    if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) Directory.Delete(PrefabMigrationTemporaryCopy.Dir, true);
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AReadOnlyFileStopsTheRunBeforeAnythingIsWritten(string version) {
            using (var work = Prepare(version)) {
                work.lockedFile = Path.Combine(work.dir, "A Variant.prefab");
                File.SetAttributes(work.lockedFile, FileAttributes.ReadOnly);
                try {
                    var outcome = PrefabMigration.MigrateProject();

                    Assert.That(outcome.refused, Is.EqualTo(SpsLocalization.Get("prefabMigration.result.readOnlyFiles", 1)));
                    Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                    Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
                } finally {
                    // A copy of a read-only file is read-only too, and would keep the folder from being deleted.
                    if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) {
                        foreach (var copy in Directory.GetFiles(PrefabMigrationTemporaryCopy.Dir, "*", SearchOption.AllDirectories)) {
                            File.SetAttributes(copy, FileAttributes.Normal);
                        }
                    }
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ThePreviewCountsWhatWillBeRewritten(string version) {
            using (var work = Prepare(version)) {
                string text = null;
                var prefabs = 0;
                var scenes = 0;
                var components = 0;

                var outcome = PrefabMigration.MigrateProject(confirm: survey => {
                    var files = survey.Files();
                    prefabs = files.Count(p => p.EndsWith(".prefab"));
                    scenes = files.Count(p => p.EndsWith(".unity"));
                    components = survey.items.Count;
                    text = PrefabMigration.PreviewText(survey);
                    return false;
                });

                Assert.That(components, Is.GreaterThan(0));
                Assert.That(text, Does.StartWith(SpsLocalization.Get("prefabMigration.preview", prefabs, scenes, components)));
                Assert.That(outcome.refused, Is.EqualTo(""));
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ACompletedRunLeavesNoTemporaryCopy(string version) {
            using (var work = Prepare(version)) {
                var targets = Fixtures.Components(work.prefabPaths).Count(c => !PrefabInstanceMode.IsUpToDate(c.component));

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Assert.That(outcome.written, Is.EqualTo(targets));
                Assert.That(outcome.mismatched, Is.Empty);
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AMigrationDoesNotStartWhileATemporaryCopyIsLeft(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.refused, Is.Not.Null);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ALeftoverTemporaryCopyIsNotPutBackOverUnsavedPrefabChanges(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);
                var prefabPath = work.dir + "/A.prefab";
                EditorUtility.SetDirty(Socket(prefabPath));

                var asked = false;
                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => {
                    asked = true;
                    return true;
                });

                Assert.That(asked, Is.False);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(EditorUtility.IsDirty(Socket(prefabPath)), Is.True, "the prefab asset lost its unsaved changes");
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ALeftoverTemporaryCopyIsNotPutBackWhilePrefabModeIsOpen(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);
                try {
                    Assert.That(PrefabStageUtility.OpenPrefab(work.dir + "/Outer.prefab"), Is.Not.Null, "Prefab Mode did not open");

                    var asked = false;
                    PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => {
                        asked = true;
                        return true;
                    });

                    Assert.That(asked, Is.False);
                    Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                    Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                } finally {
                    StageUtility.GoToMainStage();
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ALeftoverTemporaryCopyIsOnlyPutBackWhenTheUserAgrees(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);

                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => false);

                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);

                // As the editor does when it starts again after the interrupted run.
                Fixtures.ImportTogether(work.prefabPaths);
                IReadOnlyList<string> asked = null;
                var importErrors = ImportErrors(() => PrefabMigrationTemporaryCopy.RecoverInterrupted(files => {
                    asked = files;
                    return true;
                }));

                Assert.That(importErrors, Is.Empty, "imports refused while the files were put back");
                Assert.That(asked, Is.EquivalentTo(work.assetPaths));
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ALeftoverTemporaryCopyIsNotPutBackOverUnsavedSceneChanges(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetSceneByPath(work.mainPath));

                var asked = false;
                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => {
                    asked = true;
                    return true;
                });

                var scene = SceneManager.GetSceneByPath(work.mainPath);
                Assert.That(asked, Is.False);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(scene.isLoaded && scene.isDirty, Is.True, "the scene was not left open with its changes");
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void CreateRefusesToReplaceALeftoverTemporaryCopy(string version) {
            using (var work = Prepare(version)) {
                var files = Fixtures.Hashes(work.dir).Keys.Select(file => work.dir + "/" + file).ToList();
                PrefabMigrationTemporaryCopy.Create(files);
                var before = HashesOfCopy();

                Assert.Throws<System.InvalidOperationException>(() => PrefabMigrationTemporaryCopy.Create(files));

                Assert.That(HashesOfCopy(), Is.EqualTo(before));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
            }
        }

        [Test]
        public void TheQuestionIsAskedOncePerEditorSession() {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) Assert.Ignore("A temporary copy is already there");

            var key = PrefabMigrationTemporaryCopy.AskedKey;
            var was = SessionState.GetBool(key, false);
            try {
                SessionState.EraseBool(key);
                Assert.That(PrefabMigrationTemporaryCopy.ShouldAskOnLoad(), Is.False, "no folder, first load");
                Assert.That(PrefabMigrationTemporaryCopy.ShouldAskOnLoad(), Is.False, "no folder, second load");

                SessionState.EraseBool(key);
                Directory.CreateDirectory(PrefabMigrationTemporaryCopy.Dir);
                Assert.That(PrefabMigrationTemporaryCopy.ShouldAskOnLoad(), Is.True, "first load");
                Assert.That(PrefabMigrationTemporaryCopy.ShouldAskOnLoad(), Is.False, "second load");
            } finally {
                PrefabMigrationTemporaryCopy.Discard();
                SessionState.SetBool(key, was);
            }
        }

        private class Work : System.IDisposable {
            public string dir, mainPath, listedPath, migratedCopies;
            public List<string> prefabPaths, assetPaths;
            public Dictionary<string, string> original;
            public string version;
            public bool wasUnlocked;
            public string lockedFile;

            public void Dispose() {
                if (lockedFile != null && File.Exists(lockedFile)) File.SetAttributes(lockedFile, FileAttributes.Normal);
                PrefabMigrationTemporaryCopy.Discard();
                if (migratedCopies != null && Directory.Exists(migratedCopies)) Directory.Delete(migratedCopies, true);
                Fixtures.SetUnlocked(wasUnlocked);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        private static Work Prepare(string version) {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");

            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var work = new Work { version = version, wasUnlocked = Fixtures.SetUnlocked(true) };
            try {
                work.dir = Fixtures.CopyFixtures(version);
                work.mainPath = work.dir + "/main.unity";
                work.listedPath = work.dir + "/listed.unity";
                work.prefabPaths = Fixtures.PrefabPaths(work.dir);
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                if (Fixtures.Components(work.prefabPaths).All(c => PrefabInstanceMode.IsUpToDate(c.component))) {
                    Assert.Ignore("nothing to migrate");
                }
                work.original = Fixtures.Hashes(work.dir);
                work.assetPaths = work.original.Keys.Select(file => work.dir + "/" + file).ToList();
                return work;
            } catch {
                work.Dispose();
                throw;
            }
        }

        /** Leaves the files as they are when unity dies halfway through saving: the first half migrated, the rest not. */
        private static void Interrupt(Work work) {
            work.migratedCopies = Path.Combine(Path.GetTempPath(), "spsndmf-migrated-" + System.Guid.NewGuid().ToString("N"));
            Fixtures.MigrateWholeProject();
            Directory.CreateDirectory(work.migratedCopies);
            foreach (var file in work.original.Keys) File.Copy(Path.Combine(work.dir, file), Path.Combine(work.migratedCopies, file));
            Assert.That(work.original.Keys.Where(file => Fixtures.Hashes(work.dir)[file] != work.original[file]), Is.Not.Empty, "the migration wrote nothing");

            foreach (var file in work.original.Keys) {
                File.Copy(Path.Combine(Fixtures.FixtureRoot(), work.version, file), Path.Combine(work.dir, file), true);
            }
            Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
            Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original), "the fixtures were not put back for the test");

            PrefabMigrationTemporaryCopy.Create(work.assetPaths);
            Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
            foreach (var file in work.original.Keys.OrderBy(f => f, System.StringComparer.Ordinal).Take(work.original.Count / 2 + 1)) {
                File.Copy(Path.Combine(work.migratedCopies, file), Path.Combine(work.dir, file), true);
            }
            Assert.That(Fixtures.Hashes(work.dir), Is.Not.EqualTo(work.original), "the interrupted run changed nothing");
        }

        private static List<string> ImportErrors(System.Action action) {
            var found = new List<string>();
            Application.LogCallback collect = (message, trace, type) => {
                if (message.Contains("Build asset version error")) found.Add(message);
            };
            Application.logMessageReceived += collect;
            try {
                action();
            } finally {
                Application.logMessageReceived -= collect;
            }
            return found;
        }

        private static System.Action<PrefabMigrationRun.Stage> FailAt(PrefabMigrationRun.Stage at) {
            return stage => {
                if (stage == at) throw new System.Exception("failure injected at " + stage);
            };
        }

        private static Dictionary<string, string> Values(Work work) {
            return Fixtures.Components(work.prefabPaths).ToDictionary(c => c.key, c => Fixtures.Describe(c.component));
        }

        private static void AssertPutBack(Work work, PrefabMigrationRun.Outcome outcome, Dictionary<string, string> values, List<string> importErrors) {
            Assert.That(outcome.completed, Is.False);
            Assert.That(outcome.restored, Is.True, outcome.error?.ToString());
            Assert.That(
                importErrors.Select(e => "import refused: " + e).Concat(ValueDifferences(work, values)),
                Is.Empty, "right after putting the files back");
            Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original), "files after putting them back");
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original), "files after saving what was left in memory");
            Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
            Assert.That(ValueDifferences(work, values), Is.Empty, "values after re-importing");
        }

        private static List<string> ValueDifferences(Work work, Dictionary<string, string> values) {
            var after = Values(work);
            return values.Keys.Union(after.Keys)
                .Where(key => !values.ContainsKey(key) || !after.ContainsKey(key) || after[key] != values[key])
                .Select(key => key + "\n" + Fixtures.Difference(
                    values.TryGetValue(key, out var was) ? was : "",
                    after.TryGetValue(key, out var now) ? now : null))
                .ToList();
        }

        private static Dictionary<string, string> HashesOfCopy() {
            using (var md5 = System.Security.Cryptography.MD5.Create()) {
                return Directory.GetFiles(PrefabMigrationTemporaryCopy.Dir, "*", SearchOption.AllDirectories)
                    .ToDictionary(f => f, f => System.BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(f))));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ATemporaryCopyThatCouldNotBePutBackIsKept(string version) {
            var exceptions = new List<string>();
            Application.LogCallback collect = (message, trace, type) => {
                if (type == LogType.Exception) exceptions.Add(message);
            };
            var switched = 0;
            EditorSceneManager.NewSceneCreatedCallback onCreated = (scene, setup, mode) => switched++;
            using (var work = Prepare(version)) {
                var setup = EditorSceneManager.GetSceneManagerSetup();
                PrefabMigrationTemporaryCopy.Create(work.assetPaths);
                work.lockedFile = Path.Combine(work.dir, Path.GetFileName(work.assetPaths[0]));
                File.SetAttributes(work.lockedFile, FileAttributes.ReadOnly);

                Application.logMessageReceived += collect;
                EditorSceneManager.newSceneCreated += onCreated;
                try {
                    Assert.DoesNotThrow(() => PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => true));
                } finally {
                    Application.logMessageReceived -= collect;
                    EditorSceneManager.newSceneCreated -= onCreated;
                }

                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.True);
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(exceptions, Has.Some.Contain("UnauthorizedAccess"), "the copy back did not fail on the read-only file");
                Assert.That(switched, Is.GreaterThan(0), "the scenes were never switched, so the restore of them is not shown");
                var after = EditorSceneManager.GetSceneManagerSetup();
                Assert.That(
                    after.Select(s => (s.path, s.isLoaded, s.isActive)),
                    Is.EqualTo(setup.Select(s => (s.path, s.isLoaded, s.isActive))));
            }
        }

        private static VRCFuryHapticSocket Socket(string prefabPath) {
            return AssetDatabase.LoadAllAssetsAtPath(prefabPath).OfType<VRCFuryHapticSocket>().First();
        }

        private static IEnumerable<(string key, VRCFuryComponent component)> WithOriginalSource(List<string> prefabPaths, string sourcePath) {
            var originalSource = Socket(sourcePath);
            return Fixtures.Components(prefabPaths)
                .Where(c => c.component == originalSource || PrefabUtility.GetCorrespondingObjectFromOriginalSource(c.component) == originalSource);
        }
    }
}
