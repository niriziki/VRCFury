using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VF.Component;
using VF.Inspector;
using VF.Prefabs;
using Object = UnityEngine.Object;

namespace VF.Tests {
    /**
     * Runs the whole-project migration, the way the menu does, on prefabs and scenes that released versions of this
     * package saved (tools/spsndmf/migration-fixtures, one folder per version), and checks what must hold afterwards.
     *
     * The migration rewrites every prefab and scene of the project it runs in, so these tests only run in a project
     * that says it exists for them (ProjectSettings/SpsNdmfVerificationProject.txt).
     */
    [Category("VRCFury")]
    public class PrefabMigrationFixtureTest {
        internal const string Marker = "ProjectSettings/SpsNdmfVerificationProject.txt";
        internal const string WorkDir = "Assets/SpsMigrationFixtureRun";

        private class Outcome {
            public string failure;
            public string result;
            public readonly Dictionary<string, string> expected = new Dictionary<string, string>();
            public readonly Dictionary<string, string> actual = new Dictionary<string, string>();
            public readonly List<string> notUpToDate = new List<string>();
            public readonly List<string> actionOverrides = new List<string>();
            public PrefabMigrationRun.Outcome secondRun;
            public readonly List<string> changedBySecondRun = new List<string>();
            public string listedScene;
            public int actionsChecked;
            public readonly List<string> actionEditNotReaching = new List<string>();
        }

        private static readonly Dictionary<string, Outcome> outcomes = new Dictionary<string, Outcome>();

        internal static string FixtureRoot() {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PrefabMigration).Assembly);
            if (package == null) return null;
            var root = Path.Combine(Path.GetDirectoryName(package.resolvedPath) ?? "", "tools", "spsndmf", "migration-fixtures");
            return Directory.Exists(root) ? root : null;
        }

        public static IEnumerable<string> Versions() {
            var root = FixtureRoot();
            if (root == null) return new[] { "(no fixtures)" };
            return Directory.GetDirectories(root).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        private static Outcome Get(string version) {
            if (!File.Exists(Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");
            if (!outcomes.TryGetValue(version, out var outcome)) {
                outcomes[version] = outcome = new Outcome();
                // The migration loads every asset of the project, and unity reports each broken one it meets.
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
                try {
                    Run(version, outcome);
                } catch (Exception e) {
                    outcome.failure = e.ToString();
                } finally {
                    UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                    CleanUp();
                }
            }
            Assert.That(outcome.failure, Is.Null, "the run itself failed");
            return outcome;
        }

        [OneTimeTearDown]
        public void Forget() {
            outcomes.Clear();
        }

        [TestCaseSource(nameof(Versions))]
        public void EveryObjectHoldsWhatUpstreamMakesOfItsOwnData(string version) {
            var outcome = Get(version);
            Assert.That(outcome.expected, Is.Not.Empty);
            var wrong = outcome.expected.Keys
                .Where(key => !outcome.actual.TryGetValue(key, out var actual) || actual != outcome.expected[key])
                .Select(key => key + "\n" + Difference(outcome.expected[key], outcome.actual.TryGetValue(key, out var a) ? a : null))
                .ToList();
            Assert.That(wrong, Is.Empty, outcome.result + "\n" + string.Join("\n", wrong));
        }

        [TestCaseSource(nameof(Versions))]
        public void EveryObjectIsUpToDateAfterwards(string version) {
            var outcome = Get(version);
            Assert.That(outcome.notUpToDate, Is.Empty, outcome.result);
        }

        [TestCaseSource(nameof(Versions))]
        public void NoInstanceGetsActionOverrides(string version) {
            var outcome = Get(version);
            Assert.That(outcome.actionOverrides, Is.Empty);
        }

        [TestCaseSource(nameof(Versions))]
        public void AnActionEditedInThePrefabReachesItsInstances(string version) {
            var outcome = Get(version);
            if (outcome.actionsChecked == 0) Assert.Ignore("The prefab's socket has no action");
            Assert.That(outcome.actionEditNotReaching, Is.Empty);
        }

        [TestCaseSource(nameof(Versions))]
        public void ASecondRunChangesNothing(string version) {
            var outcome = Get(version);
            Assert.That(outcome.secondRun.completed, Is.True,
                outcome.secondRun.refused + "\n" + outcome.secondRun.error + "\n" + string.Join("\n", outcome.secondRun.mismatched));
            Assert.That(outcome.secondRun.written, Is.EqualTo(0));
            Assert.That(outcome.changedBySecondRun, Is.Empty);
        }

        [TestCaseSource(nameof(Versions))]
        public void ASceneThatWasListedButNotLoadedIsLeftThatWay(string version) {
            var outcome = Get(version);
            Assert.That(outcome.listedScene, Is.EqualTo("listed, not loaded"));
        }

        internal static string CopyFixtures(string version) {
            if (AssetDatabase.IsValidFolder(WorkDir)) AssetDatabase.DeleteAsset(WorkDir);
            var dir = WorkDir + "/" + version;
            Directory.CreateDirectory(dir);
            foreach (var file in Directory.GetFiles(Path.Combine(FixtureRoot(), version))) {
                File.Copy(file, Path.Combine(dir, Path.GetFileName(file)));
            }
            AssetDatabase.Refresh();
            return dir;
        }

        internal static void CleanUp() {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(WorkDir);
        }

        internal static List<string> PrefabPaths(string dir) {
            return Directory.GetFiles(dir, "*.prefab").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToList();
        }

        internal static bool SetUnlocked(bool value) {
            var mode = typeof(PrefabInstanceMode).GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy).GetValue(null);
            var unlocked = typeof(PrefabInstanceMode).GetField("unlocked", BindingFlags.Instance | BindingFlags.NonPublic);
            var was = (bool)unlocked.GetValue(mode);
            unlocked.SetValue(mode, value);
            return was;
        }

        internal static string MigrateWholeProject() {
            return PrefabMigration.Message(PrefabMigration.MigrateProject());
        }

        private static void Run(string version, Outcome outcome) {
            var dir = CopyFixtures(version);
            var mainPath = dir + "/main.unity";
            var listedPath = dir + "/listed.unity";
            var prefabPaths = PrefabPaths(dir);

            var wasUnlocked = SetUnlocked(true);
            try {
                EditorSceneManager.OpenScene(mainPath, OpenSceneMode.Single);
                var listed = EditorSceneManager.OpenScene(listedPath, OpenSceneMode.Additive);
                Record(outcome.expected, prefabPaths, upgraded: true);
                EditorSceneManager.CloseScene(listed, false);

                outcome.result = MigrateWholeProject();

                var after = SceneManager.GetSceneByPath(listedPath);
                outcome.listedScene = !after.IsValid() ? "gone" : after.isLoaded ? "listed, loaded" : "listed, not loaded";

                Reload(mainPath, listedPath, prefabPaths);
                Record(outcome.actual, prefabPaths, upgraded: false);
                foreach (var c in Components(prefabPaths)) {
                    if (!PrefabInstanceMode.IsUpToDate(c.component)) outcome.notUpToDate.Add(c.key);
                    if (!PrefabUtility.IsPartOfPrefabInstance(c.component)) continue;
                    var so = new SerializedObject(c.component);
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(c.component);
                    var root = PrefabUtility.GetOutermostPrefabInstanceRoot(c.component);
                    foreach (var m in PrefabUtility.GetPropertyModifications(root) ?? new PropertyModification[0]) {
                        if (m.target != source) continue;
                        var prop = so.FindProperty(m.propertyPath);
                        if (m.propertyPath.StartsWith("managedReferences[")
                            || (prop != null && prop.propertyType == SerializedPropertyType.ManagedReference)) {
                            outcome.actionOverrides.Add(c.key + ": " + m.propertyPath);
                        }
                    }
                }

                EditorSceneManager.OpenScene(mainPath, OpenSceneMode.Single);
                EditorSceneManager.CloseScene(EditorSceneManager.OpenScene(listedPath, OpenSceneMode.Additive), false);
                var before = Hashes(dir);
                outcome.secondRun = PrefabMigration.MigrateProject();
                var again = Hashes(dir);
                outcome.changedBySecondRun.AddRange(before.Keys.Where(file => again[file] != before[file]));

                EditAnActionInThePrefab(outcome, dir + "/A.prefab", mainPath, listedPath, prefabPaths);
            } finally {
                SetUnlocked(wasUnlocked);
            }
        }

        internal const string FirstActionTarget = "activeActions.actions.Array.data[0].obj";

        private static void EditAnActionInThePrefab(Outcome outcome, string prefabPath, string mainPath, string listedPath, List<string> prefabPaths) {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var socket = AssetDatabase.LoadAllAssetsAtPath(prefabPath).OfType<VRCFuryHapticSocket>().FirstOrDefault();
            if (socket == null) return;
            GameObject newTarget;
            using (var so = new SerializedObject(socket)) {
                var prop = so.FindProperty(FirstActionTarget);
                if (prop == null) return;
                var current = prop.objectReferenceValue as GameObject;
                newTarget = prefab.GetComponentsInChildren<Transform>(true)
                    .Select(t => t.gameObject)
                    .First(go => go != current);
                prop.objectReferenceValue = newTarget;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(socket);
            PrefabUtility.SavePrefabAsset(prefab);
            outcome.actionsChecked = 1;

            Reload(mainPath, listedPath, prefabPaths);
            var instances = 0;
            foreach (var c in Components(new List<string>())) {
                if (!(c.component is VRCFuryHapticSocket)) continue;
                var end = c.component;
                for (var s = PrefabUtility.GetCorrespondingObjectFromSource(end); s != null; s = PrefabUtility.GetCorrespondingObjectFromSource(end)) end = s;
                if (end != AssetDatabase.LoadAllAssetsAtPath(prefabPath).OfType<VRCFuryHapticSocket>().First()) continue;
                using (var so = new SerializedObject(c.component)) {
                    var target = so.FindProperty(FirstActionTarget)?.objectReferenceValue;
                    var reached = target != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(target) == newTarget;
                    if (!reached) outcome.actionEditNotReaching.Add(c.key);
                }
                instances++;
            }
            if (instances == 0) outcome.actionEditNotReaching.Add("no instance of the prefab's socket in the scenes");
        }

        internal static void Reload(string mainPath, string listedPath, List<string> prefabPaths) {
            AssetDatabase.SaveAssets();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ImportTogether(prefabPaths);
            EditorSceneManager.OpenScene(mainPath, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(listedPath, OpenSceneMode.Additive);
        }

        /**
         * Importing a prefab one at a time also re-imports what depends on it, and unity refuses that for a file it
         * has not seen change yet.
         */
        internal static void ImportTogether(IEnumerable<string> paths) {
            AssetDatabase.StartAssetEditing();
            try {
                foreach (var path in paths) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            } finally {
                AssetDatabase.StopAssetEditing();
            }
        }

        internal static Dictionary<string, string> Hashes(string dir) {
            using (var md5 = MD5.Create()) {
                return Directory.GetFiles(dir)
                    .Where(file => !file.EndsWith(".meta"))
                    .ToDictionary(Path.GetFileName, file => BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(file))));
            }
        }

        internal static IEnumerable<(string key, VRCFuryComponent component)> Components(List<string> prefabPaths) {
            foreach (var path in prefabPaths) {
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(path).OfType<VRCFuryComponent>().Where(IsSps)) {
                    yield return (Path.GetFileName(path) + ": " + Where(c), c);
                }
            }
            for (var i = 0; i < SceneManager.sceneCount; i++) {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects()) {
                    foreach (var c in root.GetComponentsInChildren<VRCFuryComponent>(true).Where(IsSps)) {
                        yield return (Path.GetFileName(scene.path) + ": " + Where(c), c);
                    }
                }
            }
        }

        private static bool IsSps(VRCFuryComponent c) {
            return c is VRCFuryHapticSocket || c is VRCFuryHapticPlug;
        }

        private static string Where(UnityEngine.Component c) {
            var path = c.name;
            for (var t = c.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            return path + " (" + c.GetType().Name + ")";
        }

        /**
         * What an object builds to is what upstream's own upgrade makes of the values it has now, so that is recorded
         * before the migration and compared with the values the object holds after it.
         */
        private static void Record(Dictionary<string, string> into, List<string> prefabPaths, bool upgraded) {
            foreach (var (key, component) in Components(prefabPaths).ToList()) {
                if (!upgraded) {
                    into[key] = Describe(component);
                    continue;
                }
                GameObject scratch = null;
                try {
                    into[key] = Describe(VRCFuryComponentEditor.CreateUpgradedClone(component, out scratch));
                } finally {
                    if (scratch != null) Object.DestroyImmediate(scratch);
                }
            }
        }

        internal static string Describe(Object component) {
            var lines = new List<string>();
            using (var so = new SerializedObject(component)) {
                var it = so.GetIterator();
                var enter = true;
                while (it.Next(enter)) {
                    enter = it.propertyType != SerializedPropertyType.String && it.propertyType != SerializedPropertyType.ObjectReference;
                    if (it.depth == 0 && (it.name.StartsWith("m_") || it.name == "references"
                                          || it.name == "unityVersion" || it.name == "vrcfuryVersion")) {
                        enter = false;
                        continue;
                    }
                    if (it.propertyType == SerializedPropertyType.ManagedReference) {
                        lines.Add(it.propertyPath + " = <" + it.managedReferenceFullTypename + ">");
                    } else if (it.propertyType == SerializedPropertyType.ObjectReference) {
                        var target = it.objectReferenceValue;
                        lines.Add(it.propertyPath + " = " + (target == null ? "null" : target.name + " <" + target.GetType().Name + ">"));
                    } else if (it.propertyType == SerializedPropertyType.String || !it.hasChildren) {
                        lines.Add(it.propertyPath + " = " + it.boxedValue);
                    }
                }
            }
            return string.Join("\n", lines);
        }

        internal static string Difference(string expected, string actual) {
            if (actual == null) return "  the object is gone";
            var e = expected.Split('\n');
            var a = new HashSet<string>(actual.Split('\n'));
            var eSet = new HashSet<string>(e);
            var missing = e.Where(line => !a.Contains(line)).Select(line => "  expected " + line);
            var extra = actual.Split('\n').Where(line => !eSet.Contains(line)).Select(line => "  but was  " + line);
            return string.Join("\n", missing.Concat(extra).Take(12));
        }
    }
}
