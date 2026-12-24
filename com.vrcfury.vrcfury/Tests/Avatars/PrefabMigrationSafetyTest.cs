using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VF.Component;
using VF.Inspector;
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
                Break(instance);
                EditorSceneManager.SaveScene(instance.gameObject.scene);

                Fixtures.Reload(mainPath, listedPath, prefabPaths);
                var before = OwingInTheMigrationGroupOf(prefabPaths, sourcePath).ToDictionary(c => c.key, c => Fixtures.Describe(c.component));
                var hashes = Fixtures.Hashes(dir);
                var rest = Fixtures.Components(prefabPaths).Select(c => c.component)
                    .Where(c => !PrefabInstanceMode.IsUpToDate(c) && !Equals(PrefabMigrationRun.MigrationGroupKey(c), groupKey))
                    .ToList();
                var restFiles = rest.Select(c => {
                    var path = AssetDatabase.GetAssetPath(c);
                    return string.IsNullOrEmpty(path) ? c.gameObject.scene.path : path;
                }).Distinct().ToList();
                string preview = null;

                var result = PrefabMigration.Message(PrefabMigration.MigrateProject(confirm: survey => {
                    preview = PrefabMigration.PreviewText(survey);
                    return true;
                }));

                Fixtures.Reload(mainPath, listedPath, prefabPaths);
                var after = OwingInTheMigrationGroupOf(prefabPaths, sourcePath).ToList();
                var hashesAfter = Fixtures.Hashes(dir);
                var reason = SpsLocalization.Get("prefabMigration.blocked.broken");
                var loose = SceneManager.GetSceneByPath(mainPath).GetRootGameObjects()
                    .First(go => go.name == "Loose")
                    .GetComponent<VRCFuryHapticSocket>();

                Assert.That(
                    logs.SelectMany(l => l.Split('\n')).Any(line => line.Contains(instanceName + "/") && line.Contains(reason)),
                    "the instance was not named\n" + string.Join("\n", logs.Where(l => l.Contains(reason))));
                Assert.That(before, Is.Not.Empty);
                Assert.That(
                    prefabPaths.Select(Path.GetFileName).Where(file => hashesAfter[file] != hashes[file]),
                    Is.Empty, "prefab files changed");
                Assert.That(after.Select(c => c.key), Is.EquivalentTo(before.Keys), "components of the migration group that owe a migration");
                Assert.That(
                    after.Where(c => before.TryGetValue(c.key, out var was) && Fixtures.Describe(c.component) != was)
                        .Select(c => c.key),
                    Is.Empty, "values changed");
                Assert.That(PrefabInstanceMode.IsUpToDate(loose), Is.True, "the socket outside the migration group was not migrated\n" + result);
                Assert.That(result, Does.Contain(SpsLocalization.Get("prefabMigration.result.blocked", before.Count)));
                Assert.That(preview, Is.EqualTo(
                    SpsLocalization.Get("prefabMigration.preview",
                        restFiles.Count(p => p.EndsWith(".prefab")), restFiles.Count(p => p.EndsWith(".unity")), rest.Count)
                    + "\n\n" + SpsLocalization.Get("prefabMigration.preview.blocked", before.Count)));
                Assert.That(
                    logs.Count(l => l.StartsWith(SpsLocalization.Get("prefabMigration.log.blocked"))),
                    Is.EqualTo(1), "the list of blocked components is logged once");
            } finally {
                Fixtures.SetUnlocked(wasUnlocked);
                Application.logMessageReceived -= collect;
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AnInstanceWithOtherActionsThanItsSourceKeepsThem(string version) {
            using (var work = Prepare(version)) {
                var sourcePath = work.dir + "/A.prefab";
                OverrideTheFirstAction(InstanceOf(work, sourcePath));
                EditorSceneManager.SaveScene(SceneManager.GetSceneByPath(work.mainPath));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                var target = FirstActionTarget(InstanceOf(work, sourcePath)).name;
                Assert.That(target, Is.Not.EqualTo(FirstActionTarget(Socket(sourcePath)).name), "the instance has the action of its source");

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Assert.That(outcome.blocked, Is.Empty);
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(FirstActionTarget(InstanceOf(work, sourcePath)).name, Is.EqualTo(target));

                using (var so = new SerializedObject(Socket(sourcePath))) {
                    so.FindProperty("activeActions.actions").ClearArray();
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(InstanceOf(work, sourcePath).IsBroken(), Is.False, "broken once its source lost the action");
            }
        }

        /**
         * The instance drops the source's old-format offset and is then migrated on its own, so it holds no override
         * for the new-format offset: zero is what the old source has there too. Migrating the source fills that field.
         */
        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AnInstanceThatIsAlreadyUpToDateKeepsItsValuesWhenItsSourceIsMigrated(string version) {
            using (var work = Prepare(version)) {
                var sourcePath = work.dir + "/A.prefab";
                MigrateAnInstanceOnItsOwn(work, sourcePath);
                var before = Fixtures.Describe(InstanceOf(work, sourcePath));
                var sourceHash = Fixtures.Hashes(work.dir)["A.prefab"];

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Assert.That(outcome.blocked, Is.Empty);
                Assert.That(outcome.leftOut, Is.EqualTo(0));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(PrefabInstanceMode.IsUpToDate(Socket(sourcePath)), Is.True, "the source was not migrated");
                Assert.That(Fixtures.Hashes(work.dir)["A.prefab"], Is.Not.EqualTo(sourceHash), "A.prefab was not rewritten");
                var after = Fixtures.Describe(InstanceOf(work, sourcePath));
                Assert.That(after, Is.EqualTo(before), Fixtures.Difference(before, after));
                Assert.That(ActionOverrides(InstanceOf(work, sourcePath)), Is.Empty);

                var hashes = Fixtures.Hashes(work.dir);
                var second = PrefabMigration.MigrateProject();
                Assert.That(second.completed, Is.True, second.error + "\n" + string.Join("\n", second.mismatched));
                Assert.That(second.written, Is.EqualTo(0));
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(hashes));
            }
        }

        /** Old instances of the prefab variant inherit from an up-to-date source whose own source is old. */
        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AVariantThatIsAlreadyUpToDateKeepsItsValuesWhenItsSourceIsMigrated(string version) {
            using (var work = Prepare(version)) {
                var sourcePath = work.dir + "/A.prefab";
                var variantPath = work.dir + "/A Variant.prefab";
                if (PrefabInstanceMode.IsUpToDate(Socket(sourcePath))) Assert.Ignore("nothing to migrate");
                Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(Socket(variantPath)), Is.EqualTo(Socket(sourcePath)));
                MigrateOnItsOwn(Socket(variantPath));
                PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(variantPath));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(PrefabInstanceMode.IsUpToDate(Socket(variantPath)), Is.True, "the prefab variant was not migrated on its own");
                Assert.That(PrefabInstanceMode.IsUpToDate(Socket(sourcePath)), Is.False, "the source was migrated too");
                var before = Fixtures.Describe(Socket(variantPath));

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.completed, Is.True, "restored: " + outcome.restored + "\n" + outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Assert.That(outcome.blocked, Is.Empty);
                Assert.That(outcome.leftOut, Is.EqualTo(0));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                var after = Fixtures.Describe(Socket(variantPath));
                Assert.That(after, Is.EqualTo(before), Fixtures.Difference(before, after));
                Assert.That(
                    Fixtures.Components(work.prefabPaths).Where(c => !PrefabInstanceMode.IsUpToDate(c.component)).Select(c => c.key),
                    Is.Empty, "still owe a migration");

                var hashes = Fixtures.Hashes(work.dir);
                var second = PrefabMigration.MigrateProject();
                Assert.That(second.completed, Is.True, second.error + "\n" + string.Join("\n", second.mismatched));
                Assert.That(second.written, Is.EqualTo(0));
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(hashes));
            }
        }

        private static void MigrateAnInstanceOnItsOwn(Work work, string sourcePath) {
            if (PrefabInstanceMode.IsUpToDate(Socket(sourcePath))) Assert.Ignore("nothing to migrate");
            MigrateOnItsOwn(InstanceOf(work, sourcePath));
            EditorSceneManager.SaveScene(SceneManager.GetSceneByPath(work.mainPath));
            Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
            Assert.That(PrefabInstanceMode.IsUpToDate(InstanceOf(work, sourcePath)), Is.True, "the instance was not migrated on its own");
            Assert.That(PrefabInstanceMode.IsUpToDate(Socket(sourcePath)), Is.False, "the source was migrated too");
        }

        private static void MigrateOnItsOwn(VRCFuryHapticSocket instance) {
            using (var so = new SerializedObject(instance)) {
                var offset = so.FindProperty("legacyOffset");
                if (offset == null) Assert.Ignore("no old-format offset");
                offset.vector3Value = Vector3.zero;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            GameObject scratch = null;
            try {
                UnitySerializationUtils.CloneSerializable(VRCFuryComponentEditor.CreateUpgradedClone(instance, out scratch), instance);
            } finally {
                if (scratch != null) Object.DestroyImmediate(scratch);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            EditorUtility.SetDirty(instance);
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AComponentTheRunDoesNotWriteIsStillVerified(string version) {
            using (var work = Prepare(version)) {
                var currentPath = work.dir + "/Current.prefab";
                InstantiateACurrentPrefabAsset(work, currentPath);
                var hashes = Fixtures.Hashes(work.dir);
                bool? kept = null, written = null;

                var outcome = PrefabMigration.MigrateProject(
                    confirm: survey => {
                        var instance = InstanceOf(work, currentPath);
                        kept = survey.kept.Contains(instance);
                        written = survey.items.Any(i => i.target == instance);
                        return true;
                    },
                    probe: stage => {
                        if (stage != PrefabMigrationRun.Stage.Written) return;
                        var instance = InstanceOf(work, currentPath);
                        instance.length = 0.123f;
                        EditorUtility.SetDirty(instance);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
                    });

                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.restored, Is.True, outcome.error?.ToString());
                Assert.That(outcome.mismatched, Has.Some.Contains("Current").And.Some.Contains("length = 0.123"));
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(hashes));
                Assert.That(kept, Is.True, "not kept");
                Assert.That(written, Is.False, "planned to be written");
            }
        }

        /** A new prefab asset with one socket that owes nothing, and an instance of it in the saved main scene. */
        private static void InstantiateACurrentPrefabAsset(Work work, string path) {
            var holder = new GameObject("Current");
            holder.AddComponent<VRCFuryHapticSocket>().name = "current";
            var prefab = PrefabUtility.SaveAsPrefabAsset(holder, path);
            Object.DestroyImmediate(holder);
            var main = SceneManager.GetSceneByPath(work.mainPath);
            PrefabUtility.InstantiatePrefab(prefab, main);
            EditorSceneManager.SaveScene(main);
            Assert.That(PrefabInstanceMode.IsUpToDate(Socket(path)), Is.True, "the prefab asset owes a migration");
            Assert.That(PrefabInstanceMode.IsUpToDate(InstanceOf(work, path)), Is.True, "the instance owes a migration");
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void EveryStoredComponentIsEitherWrittenOrKept(string version) {
            using (var work = Prepare(version)) {
                MigrateAnInstanceOnItsOwn(work, work.dir + "/A.prefab");
                InstantiateACurrentPrefabAsset(work, work.dir + "/Current.prefab");

                var outcome = PrefabMigration.MigrateProject(confirm: survey => {
                    var stored = AssetDatabase.GetAllAssetPaths().Where(p => p.EndsWith(".prefab"))
                        .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<VRCFuryComponent>()
                        .Concat(Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                            .Where(s => s.isLoaded && s.path.EndsWith(".unity"))
                            .SelectMany(s => s.GetRootGameObjects())
                            .SelectMany(root => root.GetComponentsInChildren<VRCFuryComponent>(true)))
                        .Where(c => !(c is VF.Model.VRCFury))
                        .ToList();
                    var migrated = survey.items.Where(i => i.migrate).Select(i => i.target).ToList();
                    var preserved = survey.items.Where(i => !i.migrate).Select(i => i.target).ToList();

                    Assert.That(migrated, Is.Not.Empty);
                    Assert.That(preserved, Is.Not.Empty);
                    Assert.That(survey.kept, Is.Not.Empty);
                    // Equivalence counts repetitions, so this also says that no component has two dispositions.
                    Assert.That(migrated.Concat(preserved).Concat(survey.kept), Is.EquivalentTo(stored));
                    Assert.That(migrated.Where(c => PrefabInstanceMode.IsUpToDate(c)), Is.Empty, "migrated without owing a migration");
                    Assert.That(preserved.Where(c => !PrefabInstanceMode.IsUpToDate(c)), Is.Empty, "owes a migration that is not planned");
                    Assert.That(preserved.Where(c => {
                        for (var s = PrefabUtility.GetCorrespondingObjectFromSource(c); s != null; s = PrefabUtility.GetCorrespondingObjectFromSource(s)) {
                            if (migrated.Contains(s)) return false;
                        }
                        return true;
                    }), Is.Empty, "written although no source of it is migrated");
                    Assert.That(survey.Migrating, Is.EqualTo(migrated.Count));
                    return false;
                });

                Assert.That(outcome.error, Is.Null);
                Assert.That(outcome.refused, Is.EqualTo(""), "the survey was not looked at");
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AHiddenUnsavedComponentIsNotPartOfTheRun(string version) {
            using (var work = Prepare(version)) {
                var hidden = new GameObject("Hidden") { hideFlags = HideFlags.HideAndDontSave };
                try {
                    SceneManager.MoveGameObjectToScene(hidden, SceneManager.GetSceneByPath(work.mainPath));
                    var socket = hidden.AddComponent<VRCFuryHapticSocket>();
                    UnitySerializationUtils.CloneSerializable(Socket(work.dir + "/A.prefab"), socket);
                    bool? kept = null, written = null;

                    var outcome = PrefabMigration.MigrateProject(confirm: survey => {
                        kept = survey.kept.Contains(socket);
                        written = survey.items.Any(i => i.target == socket);
                        return true;
                    });

                    Assert.That(written, Is.False, "planned to be written");
                    Assert.That(kept, Is.False, "kept");
                    Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                } finally {
                    if (hidden != null) Object.DestroyImmediate(hidden);
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AComponentThatIsSavedDespiteItsHideFlagsIsPartOfTheRun(string version) {
            using (var work = Prepare(version)) {
                var allFlags = new[] { HideFlags.DontSaveInBuild, HideFlags.DontUnloadUnusedAsset };
                VRCFuryHapticSocket Flagged(HideFlags flags) => SceneManager.GetSceneByPath(work.mainPath).GetRootGameObjects()
                    .Single(go => go.name == flags.ToString()).GetComponent<VRCFuryHapticSocket>();
                var main = SceneManager.GetSceneByPath(work.mainPath);
                foreach (var flags in allFlags) {
                    var holder = new GameObject(flags.ToString()) { hideFlags = flags };
                    SceneManager.MoveGameObjectToScene(holder, main);
                    UnitySerializationUtils.CloneSerializable(Socket(work.dir + "/A.prefab"), holder.AddComponent<VRCFuryHapticSocket>());
                }
                EditorSceneManager.SaveScene(main);
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                foreach (var flags in allFlags) {
                    Assert.That(Flagged(flags).gameObject.hideFlags, Is.EqualTo(flags));
                    Assert.That(PrefabInstanceMode.IsUpToDate(Flagged(flags)), Is.False, flags + " owes nothing");
                }
                List<HideFlags> migrated = null;

                var outcome = PrefabMigration.MigrateProject(confirm: survey => {
                    migrated = allFlags.Where(flags => survey.items.Any(i => i.migrate && i.target == Flagged(flags))).ToList();
                    return true;
                });

                Assert.That(migrated, Is.EqualTo(allFlags), "planned to be migrated");
                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                foreach (var flags in allFlags) {
                    Assert.That(PrefabInstanceMode.IsUpToDate(Flagged(flags)), Is.True, flags + " was not migrated");
                }
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ALooseActionTargetThatTheSourceDoesNotHaveIsKept(string version) {
            using (var work = Prepare(version)) {
                var sourcePath = work.dir + "/A.prefab";
                SetTheFirstActionTarget(Socket(sourcePath), null);
                PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                var main = SceneManager.GetSceneByPath(work.mainPath);
                var target = new GameObject("Loose Target");
                SceneManager.MoveGameObjectToScene(target, main);
                SetTheFirstActionTarget(InstanceOf(work, sourcePath), target);
                EditorSceneManager.SaveScene(main);
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(FirstActionTarget(Socket(sourcePath)), Is.Null, "the source has a target");
                Assert.That(FirstActionTarget(InstanceOf(work, sourcePath)), Is.Not.Null.And.Property("name").EqualTo("Loose Target"));

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.completed, Is.True, "restored: " + outcome.restored + "\n" + outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Assert.That(outcome.blocked, Is.Empty);
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(PrefabInstanceMode.IsUpToDate(InstanceOf(work, sourcePath)), Is.True, "the instance was not migrated");
                Assert.That(FirstActionTarget(Socket(sourcePath)), Is.Null, "the source got a target");
                Assert.That(FirstActionTarget(InstanceOf(work, sourcePath)), Is.Not.Null.And.Property("name").EqualTo("Loose Target"));
            }
        }

        /**
         * A reference to an asset also keeps the path of the asset. Upgrading writes the present path into the source,
         * while an instance that is already up to date still holds the one from before the asset was moved.
         */
        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AMovedClipIsNotAnotherAction(string version) {
            using (var work = Prepare(version)) {
                var sourcePath = work.dir + "/A.prefab";
                var clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, work.dir + "/clip.anim");
                var source = Socket(sourcePath);
                source.activeActions.actions.Add(new VF.Model.StateAction.AnimationClipAction { clip = clip });
                EditorUtility.SetDirty(source);
                PrefabUtility.SavePrefabAsset(AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                MigrateAnInstanceOnItsOwn(work, sourcePath);
                Assert.That(AssetDatabase.MoveAsset(work.dir + "/clip.anim", work.dir + "/moved.anim"), Is.Empty);
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.blocked, Is.Empty);
                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(PrefabInstanceMode.IsUpToDate(Socket(sourcePath)), Is.True, "the source was not migrated");
                var action = InstanceOf(work, sourcePath).activeActions.actions.OfType<VF.Model.StateAction.AnimationClipAction>().Single();
                Assert.That(AssetDatabase.GetAssetPath(action.clip.objRef), Is.EqualTo(work.dir + "/moved.anim"));
                Assert.That(ActionOverrides(InstanceOf(work, sourcePath)), Is.Empty, "cut off from the actions of its source");
            }
        }

        [Test]
        public void ABrokenComponentThatTakesNothingElseOutIsNotReportedAsLeftOut() {
            var outcome = new PrefabMigrationRun.Outcome {
                completed = true,
                written = 3,
                blocked = new List<string> { "blocked" },
                broken = new List<string> { "broken" }
            };
            var broken = "\n\n" + SpsLocalization.Get("prefabMigration.result.broken", 1);

            Assert.That(PrefabMigration.Message(outcome), Is.EqualTo(SpsLocalization.Get("prefabMigration.result.done", 3) + broken));

            outcome.written = 0;
            Assert.That(PrefabMigration.Message(outcome), Is.EqualTo(SpsLocalization.Get("prefabMigration.result.aborted", 1) + broken));
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ABrokenInstanceKeepsItsWholeGroupOut(string version) {
            using (var work = Prepare(version)) {
                var sourcePath = work.dir + "/A.prefab";
                var instance = InstanceOf(work, sourcePath);
                var instanceName = PrefabUtility.GetOutermostPrefabInstanceRoot(instance).name;
                Break(instance);
                EditorSceneManager.SaveScene(SceneManager.GetSceneByPath(work.mainPath));
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                Assert.That(InstanceOf(work, sourcePath).IsBroken(), Is.True, "the instance does not count as broken");
                var hashes = Fixtures.Hashes(work.dir);

                var outcome = PrefabMigration.MigrateProject();
                var result = PrefabMigration.Message(outcome);

                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                var hashesAfter = Fixtures.Hashes(work.dir);
                var loose = SceneManager.GetSceneByPath(work.mainPath).GetRootGameObjects()
                    .First(go => go.name == "Loose")
                    .GetComponent<VRCFuryHapticSocket>();
                var reason = SpsLocalization.Get("prefabMigration.blocked.broken");
                Assert.That(outcome.blocked.Any(line => line.Contains(instanceName + "/") && line.Contains(reason)), Is.True,
                    "the broken instance was not named\n" + string.Join("\n", outcome.blocked));
                Assert.That(
                    work.prefabPaths.Select(Path.GetFileName).Where(file => hashesAfter[file] != hashes[file]),
                    Is.Empty, "prefab files changed");
                Assert.That(PrefabInstanceMode.IsUpToDate(loose), Is.True, "the socket outside the migration group was not migrated\n" + result);
                Assert.That(outcome.leftOut, Is.GreaterThan(0));
                Assert.That(result, Does.Contain(SpsLocalization.Get("prefabMigration.result.blocked", outcome.leftOut)));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ASceneThatCannotBeSavedStopsTheRunBeforeAnythingIsLost(string version) {
            using (var work = Prepare(version)) {
                var main = SceneManager.GetSceneByPath(work.mainPath);
                SceneManager.MoveGameObjectToScene(new GameObject("Unsaved"), main);
                EditorSceneManager.MarkSceneDirty(main);

                PrefabMigrationRun.Outcome outcome;
                // A read-only scene does not do: unity clears the attribute and saves it anyway.
                using (new FileStream(Path.Combine(work.dir, "main.unity"), FileMode.Open, FileAccess.Read, FileShare.None)) {
                    outcome = PrefabMigration.MigrateProject();
                }

                main = SceneManager.GetSceneByPath(work.mainPath);
                Assert.That(outcome.refused, Is.EqualTo(SpsLocalization.Get("prefabMigration.result.saveFailed")));
                Assert.That(main.isLoaded && main.isDirty, Is.True, "the scene was not left open with its changes");
                Assert.That(main.GetRootGameObjects().Any(go => go.name == "Unsaved"), Is.True, "the unsaved object is gone");
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void WhatTheRunDidNotPlanToRewriteIsNotSaved(string version) {
            using (var work = Prepare(version)) {
                var (scenePath, prefabPath) = Unrelated(work);
                var hashes = Fixtures.Hashes(work.dir);

                var outcome = PrefabMigration.MigrateProject(confirm: survey => DirtyUnrelated(scenePath, prefabPath));

                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                var after = Fixtures.Hashes(work.dir);
                Assert.That(after[Path.GetFileName(scenePath)], Is.EqualTo(hashes[Path.GetFileName(scenePath)]), "the scene");
                Assert.That(after[Path.GetFileName(prefabPath)], Is.EqualTo(hashes[Path.GetFileName(prefabPath)]), "the prefab asset");
                var scene = SceneManager.GetSceneByPath(scenePath);
                Assert.That(scene.isLoaded && scene.GetRootGameObjects().Any(go => go.name == "Added"), Is.True, "the unsaved object is gone");
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void WhatTheRunDidNotPlanToRewriteIsNotSavedWhenTheRunFails(string version) {
            using (var work = Prepare(version)) {
                var (scenePath, prefabPath) = Unrelated(work);
                var hashes = Fixtures.Hashes(work.dir);

                var outcome = PrefabMigration.MigrateProject(
                    confirm: survey => DirtyUnrelated(scenePath, prefabPath),
                    probe: FailAt(PrefabMigrationRun.Stage.Saved));

                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.restored, Is.True, outcome.error?.ToString());
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(hashes));
                var scene = SceneManager.GetSceneByPath(scenePath);
                Assert.That(scene.isLoaded && scene.GetRootGameObjects().Any(go => go.name == "Added"), Is.True, "the unsaved object is gone");
                Assert.That(scene.isDirty, Is.True, "the scene no longer counts as unsaved");
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ASceneTheRunOpenedIsRemovedEvenWhenItIsNoLongerLoaded(string version) {
            using (var work = Prepare(version)) {
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), work.dir + "/empty.unity");
                var unloaded = false;

                var outcome = PrefabMigration.MigrateProject(probe: stage => {
                    if (stage != PrefabMigrationRun.Stage.Saved) return;
                    unloaded = EditorSceneManager.CloseScene(SceneManager.GetSceneByPath(work.mainPath), false);
                    throw new System.Exception("failure injected at " + stage);
                });

                Assert.That(unloaded, Is.True, "main.unity was not unloaded");
                Assert.That(outcome.restored, Is.True, outcome.error?.ToString());
                Assert.That(ProjectSceneSetup(), Is.EqualTo(new[] { (work.dir + "/empty.unity", true, true) }));
            }
        }

        [Test]
        public void ASceneThatCannotBeOpenedDoesNotKeepTheOthersFromBeingOpened() {
            using (var work = Prepare(Fixtures.Versions().First())) {
                EditorSceneManager.OpenScene(work.mainPath, OpenSceneMode.Single);
                var missing = work.dir + "/missing.unity";
                var loadedInside = true;

                var allLoaded = PrefabMigrationRun.WithScenesUnloaded(
                    new List<string> { work.mainPath },
                    new List<string> { missing, work.mainPath },
                    () => loadedInside = SceneManager.GetSceneByPath(work.mainPath).isLoaded);

                Assert.That(loadedInside, Is.False, "main.unity was still loaded");
                Assert.That(allLoaded, Is.False);
                Assert.That(ProjectSceneSetup().Where(s => s.path != missing), Is.EqualTo(new[] { (work.mainPath, true, true) }));
            }
        }

        /** Without NDMF's preview scene, which can be opened at any time. */
        private static List<(string path, bool isLoaded, bool isActive)> ProjectSceneSetup() {
            return EditorSceneManager.GetSceneManagerSetup()
                .Where(s => !s.path.StartsWith("Packages/"))
                .Select(s => (s.path, s.isLoaded, s.isActive))
                .ToList();
        }

        /** A saved scene without any SPS component, loaded, and a prefab asset without one. */
        private static (string scene, string prefab) Unrelated(Work work) {
            var scenePath = work.dir + "/unrelated.unity";
            var prefabPath = work.dir + "/Unrelated.prefab";
            var holder = new GameObject("Unrelated");
            PrefabUtility.SaveAsPrefabAsset(holder, prefabPath);
            Object.DestroyImmediate(holder);
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive), scenePath);
            return (scenePath, prefabPath);
        }

        private static bool DirtyUnrelated(string scenePath, string prefabPath) {
            var scene = SceneManager.GetSceneByPath(scenePath);
            SceneManager.MoveGameObjectToScene(new GameObject("Added"), scene);
            EditorSceneManager.MarkSceneDirty(scene);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            prefab.transform.localPosition = new Vector3(1, 2, 3);
            EditorUtility.SetDirty(prefab.transform);
            return true;
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ASceneWriteThatDidNotReachTheFileIsCaughtAndUndone(string version) {
            using (var work = Prepare(version)) {
                var file = Path.Combine(work.dir, "main.unity");
                var old = File.ReadAllBytes(file);
                var sceneWritten = false;

                PrefabMigrationRun.Outcome outcome = null;
                var importErrors = ImportErrors(() => outcome = PrefabMigration.MigrateProject(probe: stage => {
                    if (stage != PrefabMigrationRun.Stage.Saved) return;
                    sceneWritten = Fixtures.Hashes(work.dir)["main.unity"] != work.original["main.unity"];
                    File.WriteAllBytes(file, old);
                }));

                Assert.That(importErrors, Is.Empty, "imports refused while the files were put back");
                Assert.That(sceneWritten, Is.True, "the migration did not write the scene");
                Assert.That(outcome.mismatched, Is.Not.Empty, outcome.error?.ToString());
                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.restored, Is.True);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AnObjectThatIsNeverSavedDoesNotCauseAFalseMismatch(string version) {
            using (var work = Prepare(version)) {
                var main = SceneManager.GetSceneByPath(work.mainPath);
                var loose = main.GetRootGameObjects().First(go => go.name == "Loose").GetComponent<VRCFuryHapticSocket>();
                if (PrefabInstanceMode.IsUpToDate(loose)) Assert.Ignore("the loose socket is already up to date");
                var hidden = new GameObject("Never Saved") { hideFlags = HideFlags.HideAndDontSave };
                try {
                    SceneManager.MoveGameObjectToScene(hidden, main);
                    var target = new GameObject("Saved After It");
                    SceneManager.MoveGameObjectToScene(target, main);
                    loose.activeActions.actions.Add(new VF.Model.StateAction.ObjectToggleAction { obj = target });
                    EditorUtility.SetDirty(loose);
                    EditorSceneManager.SaveScene(main);

                    var outcome = PrefabMigration.MigrateProject();

                    Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                    Assert.That(outcome.mismatched, Is.Empty);
                } finally {
                    if (hidden != null) Object.DestroyImmediate(hidden);
                }
                Fixtures.Reload(work.mainPath, work.listedPath, work.prefabPaths);
                var reloaded = SceneManager.GetSceneByPath(work.mainPath).GetRootGameObjects()
                    .First(go => go.name == "Loose").GetComponent<VRCFuryHapticSocket>();
                var action = reloaded.activeActions.actions.OfType<VF.Model.StateAction.ObjectToggleAction>().LastOrDefault();
                Assert.That(action?.obj, Is.Not.Null.And.Property("name").EqualTo("Saved After It"));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AMalformedListOfCopiesIsNotPutBackAndDoesNotThrow(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);
                File.WriteAllText(PrefabMigrationTemporaryCopy.Dir + "/ready", "garbage\n");

                Assert.DoesNotThrow(() => PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => true));

                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.True);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AFailureWhileSurveyingSaysNothingWasRewritten(string version) {
            using (var work = Prepare(version)) {
                var setup = EditorSceneManager.GetSceneManagerSetup();
                PrefabMigrationRun.Outcome outcome = null;

                Assert.DoesNotThrow(() => outcome = PrefabMigration.MigrateProject(
                    confirm: survey => throw new System.Exception("failure injected while surveying")));

                Assert.That(outcome.refused, Is.EqualTo(SpsLocalization.Get("prefabMigration.result.notStarted")));
                Assert.That(outcome.completed, Is.False);
                Assert.That(outcome.error, Is.Not.Null);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
                Assert.That(
                    EditorSceneManager.GetSceneManagerSetup().Select(s => (s.path, s.isLoaded, s.isActive)),
                    Is.EqualTo(setup.Select(s => (s.path, s.isLoaded, s.isActive))));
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

                Assert.That(outcome.refused, Is.EqualTo(SpsLocalization.Get("prefabMigration.result.notStarted")));
                Assert.That(outcome.completed, Is.False);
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

                    Assert.That(outcome.refused, Is.EqualTo(SpsLocalization.Get("prefabMigration.result.notStarted")));
                    Assert.That(outcome.completed, Is.False);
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
        public void AListThatCannotBeDeletedDoesNotMakeACompletedRunLookInterrupted(string version) {
            AListThatCannotBeDeletedDoesNotLookInterrupted(version, fail: false);
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AListThatCannotBeDeletedDoesNotMakeAPutBackLookInterrupted(string version) {
            AListThatCannotBeDeletedDoesNotLookInterrupted(version, fail: true);
        }

        private static void AListThatCannotBeDeletedDoesNotLookInterrupted(string version, bool fail) {
            using (var work = Prepare(version)) {
                FileStream held = null;
                try {
                    var outcome = PrefabMigration.MigrateProject(probe: stage => {
                        if (stage != PrefabMigrationRun.Stage.Saved) return;
                        held = HoldTheList();
                        if (fail) throw new System.Exception("failure injected at " + stage);
                    });

                    Assert.That(held, Is.Not.Null, "the list was not held open");
                    Assert.That(outcome.completed, Is.EqualTo(!fail), outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                    Assert.That(outcome.restored, Is.EqualTo(fail), outcome.error?.ToString());
                    Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                    PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => throw new AssertionException("the user was asked"));
                    Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                } finally {
                    held?.Dispose();
                }
                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => throw new AssertionException("the user was asked"));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [Test]
        public void AnInterruptedCleanupLeavesTheCopyDealtWith() {
            using (var work = Prepare(Fixtures.Versions().First())) {
                PrefabMigrationTemporaryCopy.Create(work.assetPaths);
                var before = HashesOfCopy().Keys.ToList();
                using (HoldTheList()) {
                    PrefabMigrationTemporaryCopy.TryDiscard();
                }

                Assert.That(
                    HashesOfCopy().Keys,
                    Is.EquivalentTo(before.Append(Path.Combine(PrefabMigrationTemporaryCopy.Dir, "done"))));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
            }
        }

        [Test]
        public void ACopyThatCanBeNeitherMarkedNorDeletedSaysSo() {
            var errors = new List<string>();
            Application.LogCallback collect = (message, trace, type) => {
                if (type == LogType.Error) errors.Add(message);
            };
            using (var work = Prepare(Fixtures.Versions().First())) {
                PrefabMigrationTemporaryCopy.Create(work.assetPaths);
                Directory.CreateDirectory(PrefabMigrationTemporaryCopy.Dir + "/done");
                Application.logMessageReceived += collect;
                try {
                    using (HoldTheList()) {
                        Assert.DoesNotThrow(PrefabMigrationTemporaryCopy.TryDiscard);
                    }
                } finally {
                    Application.logMessageReceived -= collect;
                }

                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(errors, Is.EqualTo(new[] {
                    SpsLocalization.Get("prefabMigration.log.leftover", Path.GetFullPath(PrefabMigrationTemporaryCopy.Dir))
                }));
            }
        }

        /** The list can still be read, but not deleted. */
        private static FileStream HoldTheList() {
            return new FileStream(PrefabMigrationTemporaryCopy.Dir + "/ready", FileMode.Open, FileAccess.Read, FileShare.Read);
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
                var targets = Fixtures.Components(work.prefabPaths).Select(c => c.component)
                    .Where(c => !PrefabInstanceMode.IsUpToDate(c)).ToList();
                var expectedFiles = targets.Select(c => {
                    var path = AssetDatabase.GetAssetPath(c);
                    return string.IsNullOrEmpty(path) ? c.gameObject.scene.path : path;
                }).Distinct().ToList();
                string text = null;
                List<string> files = null;
                var components = 0;
                var leftOut = -1;

                var outcome = PrefabMigration.MigrateProject(confirm: survey => {
                    files = survey.Files();
                    components = survey.Migrating;
                    leftOut = survey.leftOut;
                    text = PrefabMigration.PreviewText(survey);
                    return false;
                });

                Assert.That(files, Is.EquivalentTo(expectedFiles));
                Assert.That(components, Is.EqualTo(targets.Count));
                Assert.That(leftOut, Is.EqualTo(0));
                Assert.That(text, Is.EqualTo(SpsLocalization.Get("prefabMigration.preview",
                    expectedFiles.Count(p => p.EndsWith(".prefab")), expectedFiles.Count(p => p.EndsWith(".unity")), targets.Count)));
                Assert.That(outcome.refused, Is.EqualTo(""));
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void TheModeStaysOnWhileAnInstanceStillCarriesAnOverride(string version) {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");

            var modeFile = File.Exists(ModeFile) ? File.ReadAllBytes(ModeFile) : null;
            // The check loads every asset of the project, and unity reports each broken one it meets.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                var dir = Fixtures.CopyFixtures(version);
                var mainPath = dir + "/main.unity";
                var listedPath = dir + "/listed.unity";
                Fixtures.Reload(mainPath, listedPath, Fixtures.PrefabPaths(dir));
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), dir + "/empty.unity");
                EditorSceneManager.CloseScene(EditorSceneManager.OpenScene(listedPath, OpenSceneMode.Additive), false);
                var hashes = Fixtures.Hashes(dir);

                var left = PrefabMigration.TryDisable();

                Assert.That(PrefabInstanceMode.Unlocked, Is.True);
                Assert.That(left, Has.Some.EndWith("/main.unity)"), "a prefab instance in a scene that is not open\n" + string.Join("\n", left));
                Assert.That(left, Has.Some.EndWith("/listed.unity)"), "a prefab instance in a scene that is listed but not loaded\n" + string.Join("\n", left));
                Assert.That(left, Has.Some.EndWith("/A Variant.prefab)"), "a prefab variant\n" + string.Join("\n", left));
                Assert.That(Fixtures.Hashes(dir), Is.EqualTo(hashes));
                Assert.That(SceneManager.GetSceneByPath(mainPath).IsValid(), Is.False, "main.unity was left open");
                var listed = SceneManager.GetSceneByPath(listedPath);
                Assert.That(listed.IsValid() && !listed.isLoaded, Is.True, "listed.unity is no longer listed but not loaded");
            } finally {
                Fixtures.SetUnlocked(wasUnlocked);
                PutBackModeFile(modeFile);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        [Test]
        public void TheModeGoesOffOnceNoOverrideIsLeft() {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");

            var modeFile = File.Exists(ModeFile) ? File.ReadAllBytes(ModeFile) : null;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                OnlyAnInstanceWithoutOverrides();

                var left = PrefabMigration.TryDisable();

                Assert.That(left, Is.Empty);
                Assert.That(PrefabInstanceMode.Unlocked, Is.False);
            } finally {
                Fixtures.SetUnlocked(wasUnlocked);
                PutBackModeFile(modeFile);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        [Test]
        public void TheModeStaysOnWhileUnsavedWorkIsOpen() {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");

            var modeFile = File.Exists(ModeFile) ? File.ReadAllBytes(ModeFile) : null;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                var dir = OnlyAnInstanceWithoutOverrides();
                var unsaved = SpsLocalization.Get("prefabMigration.mode.unsaved");

                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Assert.That(PrefabMigration.CannotDisableReason(), Is.EqualTo(unsaved), "a scene");
                Assert.That(PrefabMigration.TryDisable(), Is.Null);
                Assert.That(PrefabInstanceMode.Unlocked, Is.True);

                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                Assert.That(PrefabMigration.CannotDisableReason(), Is.Null);
                EditorUtility.SetDirty(Socket(dir + "/A.prefab"));
                Assert.That(PrefabMigration.CannotDisableReason(), Is.EqualTo(unsaved), "a prefab asset");
                Assert.That(PrefabMigration.TryDisable(), Is.Null);
                Assert.That(PrefabInstanceMode.Unlocked, Is.True);
            } finally {
                Fixtures.SetUnlocked(wasUnlocked);
                PutBackModeFile(modeFile);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                // Deleting the work folder unloads A.prefab along with its unsaved state.
                Fixtures.CleanUp();
            }
            Assert.That(SceneManager.GetActiveScene().isDirty, Is.False);
            Assert.That(
                Resources.FindObjectsOfTypeAll<Object>()
                    .Where(o => EditorUtility.IsDirty(o) && EditorUtility.IsPersistent(o) && AssetDatabase.GetAssetPath(o).EndsWith(".prefab"))
                    .Select(o => AssetDatabase.GetAssetPath(o)),
                Is.Empty);
        }

        [Test]
        public void TheModeStaysOnWhileATemporaryCopyIsLeft() {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");
            if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) Assert.Ignore("A temporary copy is already there");

            var modeFile = File.Exists(ModeFile) ? File.ReadAllBytes(ModeFile) : null;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                var dir = OnlyAnInstanceWithoutOverrides();
                PrefabMigrationTemporaryCopy.Create(new[] { dir + "/A.prefab" });
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);

                Assert.That(PrefabMigration.CannotDisableReason(), Is.EqualTo(SpsLocalization.Get("prefabMigration.mode.pending")));
                Assert.That(PrefabMigration.TryDisable(), Is.Null);
                Assert.That(PrefabInstanceMode.Unlocked, Is.True);
            } finally {
                PrefabMigrationTemporaryCopy.Discard();
                Fixtures.SetUnlocked(wasUnlocked);
                PutBackModeFile(modeFile);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AnAddedPrefabInstanceKeepsTheModeOn(string version) {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");

            var modeFile = File.Exists(ModeFile) ? File.ReadAllBytes(ModeFile) : null;
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                var (scenePath, variantPath) = AnInstanceAddedUnderAnotherInstance(Fixtures.CopyFixtures(version));

                var left = PrefabMigration.TryDisable();

                Assert.That(PrefabInstanceMode.Unlocked, Is.True);
                foreach (var file in new[] { scenePath, variantPath }) {
                    Assert.That(left.Any(l => l.StartsWith(nameof(VRCFuryHapticSocket)) && l.EndsWith("(" + file + ")")), Is.True,
                        "the added instance in " + file + "\n" + string.Join("\n", left));
                }
            } finally {
                Fixtures.SetUnlocked(wasUnlocked);
                PutBackModeFile(modeFile);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AnAddedPrefabInstanceKeepsItsOverridesThroughTheMigration(string version) {
            if (!File.Exists(Fixtures.Marker)) Assert.Ignore("Runs only in the migration verification project");
            if (Fixtures.FixtureRoot() == null) Assert.Ignore("The fixtures are not next to this package");
            if (Directory.Exists(PrefabMigrationTemporaryCopy.Dir)) Assert.Ignore("A temporary copy is already there");

            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var wasUnlocked = Fixtures.SetUnlocked(true);
            try {
                var dir = Fixtures.CopyFixtures(version);
                var (scenePath, variantPath) = AnInstanceAddedUnderAnotherInstance(dir);
                var oldOffset = version == "1.1408.2";
                if (oldOffset) Assert.That(PrefabInstanceMode.IsUpToDate(Socket(dir + "/A.prefab")), Is.False, "the old data is already up to date");
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var expected = AddedSockets(scenePath, variantPath).ToDictionary(p => p.Key, p => {
                    GameObject scratch = null;
                    try {
                        return Fixtures.Describe(VRCFuryComponentEditor.CreateUpgradedClone(p.Value, out scratch));
                    } finally {
                        if (scratch != null) Object.DestroyImmediate(scratch);
                    }
                });

                var outcome = PrefabMigration.MigrateProject();

                Assert.That(outcome.completed, Is.True, outcome.error + "\n" + string.Join("\n", outcome.mismatched));
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Fixtures.ImportTogether(Fixtures.PrefabPaths(dir));
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                foreach (var (key, socket) in AddedSockets(scenePath, variantPath).Select(p => (p.Key, p.Value))) {
                    if (oldOffset) Assert.That(expected[key], Does.Contain("legacyOffsetLocal.z = 0.7"), key);
                    Assert.That(expected[key], Does.Contain("tags.Array.data[0] = added"), key);
                    var now = Fixtures.Describe(socket);
                    Assert.That(now, Is.EqualTo(expected[key]), key + "\n" + Fixtures.Difference(expected[key], now));
                    Assert.That(ActionOverrides(socket), Is.Empty, key);
                }
            } finally {
                PrefabMigrationTemporaryCopy.Discard();
                Fixtures.SetUnlocked(wasUnlocked);
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                Fixtures.CleanUp();
            }
        }

        /**
         * A plain Holder prefab asset, and an instance of A.prefab added under a child of a Holder instance with the
         * socket's old-format offset and its first tag overridden: once in a scene, once inside a prefab variant of
         * Holder. Returns the scene and the prefab variant.
         */
        private static (string scene, string variant) AnInstanceAddedUnderAnotherInstance(string dir) {
            var holder = new GameObject("Holder");
            new GameObject("Child").transform.SetParent(holder.transform, false);
            var holderPrefab = PrefabUtility.SaveAsPrefabAsset(holder, dir + "/Holder.prefab");
            Object.DestroyImmediate(holder);
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/A.prefab");

            GameObject Build(Scene scene) {
                var outer = (GameObject)PrefabUtility.InstantiatePrefab(holderPrefab, scene);
                var added = (GameObject)PrefabUtility.InstantiatePrefab(a, scene);
                added.transform.SetParent(outer.transform.Find("Child"), false);
                using (var so = new SerializedObject(added.GetComponentInChildren<VRCFuryHapticSocket>(true))) {
                    so.FindProperty("legacyOffset.z").floatValue = 0.7f;
                    so.FindProperty("tags.Array.data[0]").stringValue = "added";
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                return outer;
            }

            var variantPath = dir + "/Holder Variant.prefab";
            var variant = PrefabUtility.SaveAsPrefabAsset(Build(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)), variantPath);
            Assert.That(PrefabUtility.GetPrefabAssetType(variant), Is.EqualTo(PrefabAssetType.Variant));
            Assert.That(variant.GetComponentInChildren<VRCFuryHapticSocket>(true), Is.Not.Null);
            Assert.That(holderPrefab.GetComponentInChildren<VRCFuryHapticSocket>(true), Is.Null, "the added instance reached Holder.prefab");
            var scenePath = dir + "/added.unity";
            var withAdded = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var added = Build(withAdded).transform.Find("Child").GetChild(0).gameObject;
            EditorSceneManager.SaveScene(withAdded, scenePath);
            Assert.That(PrefabUtility.IsAddedGameObjectOverride(added), Is.True);
            return (scenePath, variantPath);
        }

        private static Dictionary<string, VRCFuryHapticSocket> AddedSockets(string scenePath, string variantPath) {
            return new Dictionary<string, VRCFuryHapticSocket> {
                ["scene"] = SceneManager.GetSceneByPath(scenePath).GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<VRCFuryHapticSocket>(true)).Single(),
                ["prefab variant"] = AssetDatabase.LoadAllAssetsAtPath(variantPath).OfType<VRCFuryHapticSocket>().Single()
            };
        }

        /** A.prefab, a saved scene holding one instance of it without overrides, and another saved scene open. */
        private static string OnlyAnInstanceWithoutOverrides() {
            var dir = Fixtures.CopyFixtures(Fixtures.Versions().First());
            foreach (var file in Fixtures.Hashes(dir).Keys.Where(f => f != "A.prefab")) {
                AssetDatabase.DeleteAsset(dir + "/" + file);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/A.prefab"), scene);
            EditorSceneManager.SaveScene(scene, dir + "/only.unity");
            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), dir + "/empty.unity");
            return dir;
        }

        private const string ModeFile = "ProjectSettings/SpsNdmfPrefabInstanceMode.asset";

        private static void PutBackModeFile(byte[] contents) {
            if (contents != null) File.WriteAllBytes(ModeFile, contents);
            else if (File.Exists(ModeFile)) File.Delete(ModeFile);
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
        public void ALeftoverTemporaryCopyIsPutBackNextToAnUntitledScene(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var untitled = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(untitled);

                var asked = false;
                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => {
                    asked = true;
                    return true;
                });

                Assert.That(asked, Is.True);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(untitled.IsValid() && untitled.isLoaded, Is.True, "the untitled scene is gone");
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(untitled));
                Assert.That(SceneManager.GetSceneByPath(work.mainPath).isLoaded, Is.True, "main.unity was not loaded again");
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void APutBackThatDidNotLeaveTheFilesAsTheyWereIsNotCalledDone(string version) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var copy = HashesOfCopy();
                var prefabPath = work.dir + "/A.prefab";
                var rewritten = false;
                var errors = new List<string>();
                Application.LogCallback collect = (message, trace, type) => {
                    if (type == LogType.Error) errors.Add(message);
                };
                EditorSceneManager.SceneOpenedCallback rewrite = (scene, mode) => {
                    if (scene.path != work.mainPath) return;
                    rewritten = true;
                    File.AppendAllText(prefabPath, "\n");
                };

                Application.logMessageReceived += collect;
                EditorSceneManager.sceneOpened += rewrite;
                try {
                    PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => true);
                } finally {
                    EditorSceneManager.sceneOpened -= rewrite;
                    Application.logMessageReceived -= collect;
                }

                Assert.That(rewritten, Is.True, "main.unity was not opened again");
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(HashesOfCopy(), Is.EqualTo(copy));
                Assert.That(errors, Has.Some.Matches<string>(m => m.StartsWith("The temporary copy is kept") && m.Contains(prefabPath)));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void PuttingBackKeepsTheSceneSetup(string version) {
            using (var work = Prepare(version)) {
                EditorSceneManager.CloseScene(SceneManager.GetSceneByPath(work.listedPath), false);
                var (unrelatedPath, _) = Unrelated(work);
                SceneManager.SetActiveScene(SceneManager.GetSceneByPath(work.mainPath));
                var setup = new[] { (work.mainPath, true, true), (work.listedPath, false, false), (unrelatedPath, true, false) };
                Assert.That(ProjectSceneSetup(), Is.EqualTo(setup));
                var hashes = Fixtures.Hashes(work.dir);
                PrefabMigrationTemporaryCopy.Create(work.assetPaths);
                File.AppendAllText(work.mainPath, "\n");

                Assert.That(PrefabMigrationTemporaryCopy.Restore(EditorSceneManager.GetSceneManagerSetup()), Is.True);

                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(hashes));
                Assert.That(ProjectSceneSetup(), Is.EqualTo(setup));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ATemporaryCopyWithAMissingFileIsNotPutBack(string version) {
            ADamagedTemporaryCopyIsNotPutBack(version, File.Delete);
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ATemporaryCopyWithAChangedFileIsNotPutBack(string version) {
            ADamagedTemporaryCopyIsNotPutBack(version, copy => {
                var bytes = File.ReadAllBytes(copy);
                bytes[bytes.Length - 1] ^= 1;
                File.WriteAllBytes(copy, bytes);
            });
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AListOfCopiesThatLostALineIsNotPutBack(string version) {
            ADamagedListOfCopiesIsNotPutBack(version, (entries, seal) => entries.Skip(1).Concat(seal));
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AListOfCopiesWithALineInPlaceOfAnotherIsNotPutBack(string version) {
            ADamagedListOfCopiesIsNotPutBack(version, (entries, seal) => entries.Skip(1).Append(entries.Last()).Concat(seal));
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void ASealedListOfCopiesThatNamesOneTwiceIsNotPutBack(string version) {
            ADamagedListOfCopiesIsNotPutBack(version, (entries, seal) => {
                var twice = entries.Append(entries.Last()).ToList();
                using (var sha = System.Security.Cryptography.SHA256.Create()) {
                    var hash = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", twice)));
                    return twice.Append("sealed\t" + System.BitConverter.ToString(hash).Replace("-", ""));
                }
            });
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AListOfCopiesWhoseLastPathWasCutShortIsNotPutBack(string version) {
            ADamagedListOfCopiesIsNotPutBack(version, (entries, seal) => {
                var last = entries.Last();
                return entries.Take(entries.Count - 1).Append(last.Substring(0, last.Length - 1)).Concat(seal);
            });
        }

        private static void ADamagedListOfCopiesIsNotPutBack(
            string version, System.Func<List<string>, List<string>, IEnumerable<string>> damage
        ) {
            ADamagedTemporaryCopyIsNotPutBack(version, _ => {
                var ready = PrefabMigrationTemporaryCopy.Dir + "/ready";
                var lines = File.ReadAllLines(ready).ToLookup(line => line.StartsWith("sealed\t"));
                File.WriteAllLines(ready, damage(lines[false].ToList(), lines[true].ToList()));
            });
        }

        private static void ADamagedTemporaryCopyIsNotPutBack(string version, System.Action<string> damage) {
            using (var work = Prepare(version)) {
                Interrupt(work);
                var interrupted = Fixtures.Hashes(work.dir);
                damage(Directory.GetFiles(PrefabMigrationTemporaryCopy.Dir + "/files", "*", SearchOption.AllDirectories)
                    .OrderBy(f => f, System.StringComparer.Ordinal).Last());
                var copy = HashesOfCopy();

                PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => true);

                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(interrupted));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(HashesOfCopy(), Is.EqualTo(copy));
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

                File.WriteAllText(PrefabMigrationTemporaryCopy.Dir + "/done", "");
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False, "a copy that has been dealt with");
                PrefabMigrationTemporaryCopy.Create(files);
                Assert.That(HashesOfCopy(), Is.EqualTo(before));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True, "the new copy");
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
            var events = new List<string>();
            using (var work = Prepare(version)) {
                EditorSceneManager.SceneClosedCallback onClosed = scene => {
                    if (scene.path == work.mainPath) events.Add("closed");
                };
                EditorSceneManager.SceneOpenedCallback onOpened = (scene, mode) => {
                    if (scene.path == work.mainPath) events.Add("opened " + mode);
                };
                var setup = EditorSceneManager.GetSceneManagerSetup();
                PrefabMigrationTemporaryCopy.Create(work.assetPaths);
                work.lockedFile = Path.Combine(work.dir, Path.GetFileName(work.assetPaths[0]));
                File.AppendAllText(work.lockedFile, "\n");
                File.SetAttributes(work.lockedFile, FileAttributes.ReadOnly);

                Application.logMessageReceived += collect;
                EditorSceneManager.sceneClosed += onClosed;
                EditorSceneManager.sceneOpened += onOpened;
                try {
                    Assert.DoesNotThrow(() => PrefabMigrationTemporaryCopy.RecoverInterrupted(_ => true));
                } finally {
                    Application.logMessageReceived -= collect;
                    EditorSceneManager.sceneClosed -= onClosed;
                    EditorSceneManager.sceneOpened -= onOpened;
                }

                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.True);
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.True);
                Assert.That(exceptions, Has.Some.Contain("UnauthorizedAccess"), "the copy back did not fail on the read-only file");
                Assert.That(events, Is.EqualTo(new[] { "closed", "opened Additive" }), "main.unity was not unloaded and loaded again");
                var after = EditorSceneManager.GetSceneManagerSetup();
                Assert.That(
                    after.Select(s => (s.path, s.isLoaded, s.isActive)),
                    Is.EqualTo(setup.Select(s => (s.path, s.isLoaded, s.isActive))));
            }
        }

        [TestCaseSource(typeof(Fixtures), nameof(Fixtures.Versions))]
        public void AnUnchangedFileThatCannotBeWrittenDoesNotStopThePutBack(string version) {
            using (var work = Prepare(version)) {
                var changed = work.dir + "/A.prefab";
                var unchanged = work.dir + "/A Variant.prefab";
                PrefabMigrationTemporaryCopy.Create(new[] { changed, unchanged });
                File.AppendAllText(changed, "\n");

                bool restored;
                using (new FileStream(unchanged, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                    restored = PrefabMigrationTemporaryCopy.Restore(null);
                }

                Assert.That(restored, Is.True);
                Assert.That(Fixtures.Hashes(work.dir), Is.EqualTo(work.original));
                Assert.That(PrefabMigrationTemporaryCopy.Pending, Is.False);
                Assert.That(Directory.Exists(PrefabMigrationTemporaryCopy.Dir), Is.False);
            }
        }

        private static VRCFuryHapticSocket Socket(string prefabPath) {
            return AssetDatabase.LoadAllAssetsAtPath(prefabPath).OfType<VRCFuryHapticSocket>().First();
        }

        private static VRCFuryHapticSocket InstanceOf(Work work, string sourcePath) {
            return SceneManager.GetSceneByPath(work.mainPath).GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<VRCFuryHapticSocket>(true))
                .First(s => PrefabUtility.GetCorrespondingObjectFromSource(s) == Socket(sourcePath));
        }

        /** Aims the instance's first action at another object of the instance. */
        private static void OverrideTheFirstAction(VRCFuryHapticSocket instance) {
            var current = FirstActionTarget(instance);
            SetTheFirstActionTarget(instance, PrefabUtility.GetOutermostPrefabInstanceRoot(instance)
                .GetComponentsInChildren<Transform>(true)
                .Select(t => t.gameObject)
                .First(go => go != current));
        }

        private static Object FirstActionTarget(VRCFuryHapticSocket socket) {
            using (var so = new SerializedObject(socket)) {
                return so.FindProperty(Fixtures.FirstActionTarget)?.objectReferenceValue;
            }
        }

        private static void SetTheFirstActionTarget(VRCFuryHapticSocket socket, GameObject target) {
            using (var so = new SerializedObject(socket)) {
                var prop = so.FindProperty(Fixtures.FirstActionTarget);
                if (prop == null) Assert.Ignore("The prefab's socket has no action");
                prop.objectReferenceValue = target;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(socket);
        }

        private static List<string> ActionOverrides(VRCFuryComponent instance) {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(instance);
            using (var so = new SerializedObject(instance)) {
                return new[] { PrefabUtility.GetOutermostPrefabInstanceRoot(instance), PrefabUtility.GetNearestPrefabInstanceRoot(instance) }
                    .SelectMany(root => PrefabUtility.GetPropertyModifications(root) ?? new PropertyModification[0])
                    .Where(m => m.target == source && (m.propertyPath.StartsWith("managedReferences[")
                                                       || so.FindProperty(m.propertyPath)?.propertyType == SerializedPropertyType.ManagedReference))
                    .Select(m => m.propertyPath)
                    .ToList();
            }
        }

        /** Makes it one that a newer version saved. */
        private static void Break(VRCFuryComponent component) {
            using (var so = new SerializedObject(component)) {
                so.FindProperty("version").intValue = 999999;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /** The components a blocked migration group leaves out: those of the group that owe a migration, plugs included. */
        private static IEnumerable<(string key, VRCFuryComponent component)> OwingInTheMigrationGroupOf(List<string> prefabPaths, string sourcePath) {
            var groupKey = PrefabMigrationRun.MigrationGroupKey(Socket(sourcePath));
            return Fixtures.Components(prefabPaths)
                .Where(c => Equals(PrefabMigrationRun.MigrationGroupKey(c.component), groupKey)
                            && !c.component.IsBroken() && !PrefabInstanceMode.IsUpToDate(c.component));
        }
    }
}
