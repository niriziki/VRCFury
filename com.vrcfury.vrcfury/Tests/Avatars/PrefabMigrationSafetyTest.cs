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
        public void AnInterruptedRunIsPutBackWhenTheUserAgrees(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);

                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => true);

                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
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

                IReadOnlyList<string> asked = null;
                PrefabMigrationTemporaryCopy.RecoverInterrupted(files => {
                    asked = files;
                    return true;
                });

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
