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
