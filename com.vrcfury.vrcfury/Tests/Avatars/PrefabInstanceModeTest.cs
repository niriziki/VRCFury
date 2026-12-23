using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VF.Component;
using VF.Model;
using VF.Model.StateAction;
using VF.Prefabs;
using VF.Upgradeable;
using Object = UnityEngine.Object;

namespace VF.Tests {
    [Category("VRCFury")]
    public class PrefabInstanceModeTest {
        internal class UnlistedMigrationComponent : VRCFuryComponent {
            [SerializeField] public int units;

            public override bool Upgrade(int fromVersion) {
                if (units < 0) {
                    units = 0;
                    return true;
                }
                return false;
            }
        }

        [Test]
        public void AMigrationNoListNamesIsStillSeen() {
            var obj = new GameObject("Unlisted");
            try {
                var c = obj.AddComponent<UnlistedMigrationComponent>();
                c.units = -1;
                Assert.That(PrefabInstanceMode.IsUpToDate(c), Is.False);
                c.units = 0;
                Assert.That(PrefabInstanceMode.IsUpToDate(c), Is.True);
            } finally {
                Object.DestroyImmediate(obj);
            }
        }

        /**
         * A new component starts up to date, and one whose serialized migration flag is cleared is not.
         */
        [Test]
        public void AComponentThatStillOwesAFlagMigrationIsNotUpToDate() {
            var checkedFlags = 0;
            foreach (var type in TypeCache.GetTypesDerivedFrom<VRCFuryComponent>().Where(t => !t.IsAbstract && t != typeof(VRCFury))) {
                var obj = new GameObject(type.Name);
                try {
                    var c = (VRCFuryComponent)obj.AddComponent(type);
                    Assert.That(PrefabInstanceMode.IsUpToDate(c), Is.True, type.Name);
                    var flags = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
                        .Where(f => f.FieldType == typeof(bool) && f.IsDefined(typeof(SerializeField), false))
                        .Where(f => (bool)f.GetValue(c));
                    foreach (var flag in flags) {
                        flag.SetValue(c, false);
                        Assert.That(PrefabInstanceMode.IsUpToDate(c), Is.False, $"{type.Name}.{flag.Name}");
                        flag.SetValue(c, true);
                        checkedFlags++;
                    }
                } finally {
                    Object.DestroyImmediate(obj);
                }
            }
            Assert.That(checkedFlags, Is.GreaterThanOrEqualTo(1), "the flags were not found");
        }

        [Test]
        public void AnOldVersionIsNotUpToDate() {
            var obj = new GameObject("Socket");
            try {
                var socket = obj.AddComponent<VRCFuryHapticSocket>();
                Assert.That(PrefabInstanceMode.IsUpToDate(socket), Is.True);
                ((IUpgradeable)socket).Version = 1;
                Assert.That(PrefabInstanceMode.IsUpToDate(socket), Is.False);
            } finally {
                Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public void ARenamedAssetIsNotAMigration() {
            var obj = new GameObject("Plug");
            var texture = new Texture2D(1, 1);
            try {
                var plug = obj.AddComponent<VRCFuryHapticPlug>();
                plug.textureMask = texture;
                plug.textureMask.id = "stale|old.png|old";
                Assert.That(PrefabInstanceMode.IsUpToDate(plug), Is.True);
            } finally {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void TheCheckLeavesTheComponentAndTheHooksAlone() {
            var obj = new GameObject("Both");
            try {
                var socket = obj.AddComponent<VRCFuryHapticSocket>();
                var plug = obj.AddComponent<VRCFuryHapticPlug>();
                foreach (var c in new VRCFuryComponent[] { socket, plug }) {
                    ((IUpgradeable)c).Version = 1;
                    var json = EditorJsonUtility.ToJson(c);
                    var sync = GuidWrapper.SyncExt;
                    var fake = VRCFury.RunningFakeUpgrade;
                    var objects = Resources.FindObjectsOfTypeAll(c.GetType()).Length;
                    Assert.That(PrefabInstanceMode.IsUpToDate(c), Is.False);
                    Assert.That(EditorJsonUtility.ToJson(c), Is.EqualTo(json));
                    Assert.That(GuidWrapper.SyncExt, Is.SameAs(sync));
                    Assert.That(VRCFury.RunningFakeUpgrade, Is.EqualTo(fake));
                    Assert.That(Resources.FindObjectsOfTypeAll(c.GetType()).Length, Is.EqualTo(objects));
                }
            } finally {
                Object.DestroyImmediate(obj);
            }
        }

        [Test]
        public void AnActionAimedInsideThePrefabIsNotAnOverride() {
            var path = "Assets/PrefabInstanceModeTest-" + Guid.NewGuid().ToString("N") + ".prefab";
            var obj = new GameObject("Socket");
            GameObject instance = null;
            try {
                var inside = new GameObject("Inside");
                inside.transform.SetParent(obj.transform, false);
                new GameObject("Other").transform.SetParent(obj.transform, false);
                obj.AddComponent<VRCFuryHapticSocket>().activeActions.actions.Add(new ObjectToggleAction { obj = inside });
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var source = prefab.GetComponent<VRCFuryHapticSocket>();
                var copy = instance.GetComponent<VRCFuryHapticSocket>();

                Assert.That(PrefabMigrationRun.ActionsDiffer(copy, copy, source), Is.False);

                var action = (ObjectToggleAction)copy.activeActions.actions[0];
                action.obj = instance.transform.Find("Other").gameObject;
                Assert.That(PrefabMigrationRun.ActionsDiffer(copy, copy, source), Is.True, "another object of the instance");
                action.obj = null;
                Assert.That(PrefabMigrationRun.ActionsDiffer(copy, copy, source), Is.True, "cleared while the object is there");
                Object.DestroyImmediate(instance.transform.Find("Inside").gameObject);
                Assert.That(PrefabMigrationRun.ActionsDiffer(copy, copy, source), Is.False, "the object is deleted from the instance");
            } finally {
                if (instance != null) Object.DestroyImmediate(instance);
                Object.DestroyImmediate(obj);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void TheIdOfAMissingAssetTellsActionsApart() {
            var objects = new[] { new GameObject("A"), new GameObject("B") };
            try {
                var sockets = objects.Select(o => o.AddComponent<VRCFuryHapticSocket>()).ToList();
                foreach (var socket in sockets) {
                    var clip = new GuidAnimationClip { id = "11111111111111111111111111111111|Assets/Gone.anim" };
                    socket.activeActions.actions.Add(new AnimationClipAction { clip = clip });
                }
                Assert.That(PrefabMigrationRun.ActionsDiffer(sockets[0], sockets[0], sockets[1]), Is.False);
                ((AnimationClipAction)sockets[1].activeActions.actions[0]).clip.id = "22222222222222222222222222222222|Assets/Gone.anim";
                Assert.That(PrefabMigrationRun.ActionsDiffer(sockets[0], sockets[0], sockets[1]), Is.True);
            } finally {
                foreach (var o in objects) Object.DestroyImmediate(o);
            }
        }

        [Test]
        public void EntriesThatHoldActionsAreLockedOnAPrefabInstance() {
            var path = "Assets/PrefabInstanceModeTest-" + Guid.NewGuid().ToString("N") + ".prefab";
            var obj = new GameObject("Socket");
            GameObject instance = null;
            try {
                obj.AddComponent<VRCFuryHapticSocket>();
                obj.AddComponent<VRCFuryHapticPlug>();
                var prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
                instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                bool Locks(VRCFuryComponent c, string list) {
                    using (var so = new SerializedObject(c)) return PrefabInstanceMode.LocksEntries(so.FindProperty(list));
                }
                foreach (var type in new[] { typeof(VRCFuryHapticSocket), typeof(VRCFuryHapticPlug) }) {
                    var onInstance = (VRCFuryComponent)instance.GetComponent(type);
                    var onAsset = (VRCFuryComponent)prefab.GetComponent(type);
                    Assert.That(Locks(onInstance, "depthActions2"), Is.True, type.Name);
                    Assert.That(Locks(onAsset, "depthActions2"), Is.False, type.Name);
                }
                Assert.That(Locks(instance.GetComponent<VRCFuryHapticSocket>(), "activeActions.actions"), Is.True);
                Assert.That(Locks(instance.GetComponent<VRCFuryHapticSocket>(), "tags"), Is.False);
                Assert.That(Locks(instance.GetComponent<VRCFuryHapticSocket>(), "guidedPathStops"), Is.False);
                Assert.That(Locks(instance.GetComponent<VRCFuryHapticPlug>(), "includeTags"), Is.False);
            } finally {
                if (instance != null) Object.DestroyImmediate(instance);
                Object.DestroyImmediate(obj);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void DescribeTellsApartTwoObjectsOfTheSameName() {
            var objects = new[] { new GameObject("Same"), new GameObject("Same"), new GameObject("A"), new GameObject("B") };
            try {
                var a = objects[2].AddComponent<VRCFuryHapticSocket>();
                var b = objects[3].AddComponent<VRCFuryHapticSocket>();
                a.activeActions.actions.Add(new ObjectToggleAction { obj = objects[0] });
                b.activeActions.actions.Add(new ObjectToggleAction { obj = objects[1] });

                Assert.That(PrefabMigrationRun.Describe(a), Is.Not.EqualTo(PrefabMigrationRun.Describe(b)));

                ((ObjectToggleAction)b.activeActions.actions[0]).obj = objects[0];
                Assert.That(PrefabMigrationRun.Describe(a), Is.EqualTo(PrefabMigrationRun.Describe(b)));
            } finally {
                foreach (var o in objects) Object.DestroyImmediate(o);
            }
        }

        /** The setting is only safe because upstream's own upgrade leaves a prefab asset alone while it is on. */
        [Test]
        public void UpstreamsUpgradeLeavesAPrefabAssetAloneWhileTheSettingIsOn() {
            var path = "Assets/PrefabInstanceModeTest-" + Guid.NewGuid().ToString("N") + ".prefab";
            var obj = new GameObject("Socket");
            var wasUnlocked = PrefabMigrationFixtureTest.SetUnlocked(true);
            try {
                ((IUpgradeable)obj.AddComponent<VRCFuryHapticSocket>()).Version = 1;
                PrefabUtility.SaveAsPrefabAsset(obj, path);
                VRCFuryHapticSocket Asset() => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<VRCFuryHapticSocket>();
                Assert.That(PrefabInstanceMode.IsUpToDate(Asset()), Is.False, "the prefab asset was saved up to date");

                Asset().Upgrade();
                Assert.That(PrefabInstanceMode.IsUpToDate(Asset()), Is.False, "the prefab asset");

                var stage = PrefabStageUtility.OpenPrefab(path);
                Assert.That(stage, Is.Not.Null, "Prefab Mode did not open");
                var contents = stage.prefabContentsRoot.GetComponent<VRCFuryHapticSocket>();
                contents.Upgrade();
                Assert.That(PrefabInstanceMode.IsUpToDate(contents), Is.False, "the prefab asset opened in Prefab Mode");
                StageUtility.GoToMainStage();

                PrefabMigrationFixtureTest.SetUnlocked(false);
                Asset().Upgrade();
                Assert.That(PrefabInstanceMode.IsUpToDate(Asset()), Is.True, "with the setting off");
            } finally {
                StageUtility.GoToMainStage();
                PrefabMigrationFixtureTest.SetUnlocked(wasUnlocked);
                Object.DestroyImmediate(obj);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void AnOpenPrefabStageIsAReasonNotToRun() {
            var path = "Assets/PrefabInstanceModeTest-" + Guid.NewGuid().ToString("N") + ".prefab";
            var obj = new GameObject("Socket");
            try {
                PrefabUtility.SaveAsPrefabAsset(obj, path);
                Assert.That(PrefabStageUtility.OpenPrefab(path), Is.Not.Null, "Prefab Mode did not open");

                Assert.That(PrefabMigration.CannotRunReason(), Is.EqualTo(SpsLocalization.Get("prefabMigration.result.prefabStage")));
            } finally {
                StageUtility.GoToMainStage();
                Object.DestroyImmediate(obj);
                AssetDatabase.DeleteAsset(path);
            }
        }

        [Test]
        public void EveryMessageExistsInBothLanguages() {
            var folder = AssetDatabase.FindAssets("ja-JP")
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(p => p.EndsWith("Prefabs/Localization/ja-JP.json"));
            HashSet<string> Read(string language) {
                var keys = System.Text.RegularExpressions.Regex.Matches(
                        File.ReadAllText(folder.Replace("ja-JP", language)), "^\\s*\"([^\"]+)\":", System.Text.RegularExpressions.RegexOptions.Multiline)
                    .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).ToList();
                var distinct = new HashSet<string>(keys);
                Assert.That(keys.Count, Is.EqualTo(distinct.Count), language + " has a key twice");
                return distinct;
            }
            var ja = Read("ja-JP");
            var en = Read("en-US");

            Assert.That(ja, Is.EquivalentTo(en));
            var required = new[] {
                "title", "ok", "cancel", "notice", "notice.button",
                "mode.disableConfirm", "mode.unsaved", "mode.progress.title", "mode.disableOk", "mode.disabled", "mode.disableRefused",
                "run.confirm", "run.ok", "preview", "preview.blocked", "preview.ok",
                "result.upToDate", "result.unsavedScene", "result.playMode", "result.prefabStage", "result.readOnlyFiles",
                "result.aborted", "result.done", "result.blocked", "result.skipped", "result.broken", "result.rolledBack",
                "result.saveFailed", "result.notStarted", "mode.pending", "progress.verifying",
                "log.blocked", "log.skipped", "log.broken", "log.mismatched", "log.unsaved",
                "log.pending", "log.pendingFiles", "log.leftover",
                "blocked.componentCount", "blocked.failed", "blocked.broken",
                "recovered", "restoreFailed", "recover.confirm", "recover.ok", "recover.later", "recover.unsaved",
                "actionsLocked"
            };
            Assert.That(required.Select(k => "prefabMigration." + k).Where(k => !ja.Contains(k)), Is.Empty);
            Assert.That(ja.Contains("prefabMigration.recover.dirtyScenes"), Is.False);
            Assert.That(en.Contains("prefabMigration.recover.dirtyScenes"), Is.False);
            Assert.That(ja.Contains("prefabMigration.log.aborted"), Is.False);
        }

        [Test]
        public void AllBlockedIsNotCalledUpToDate() {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try {
                var outcome = new PrefabMigrationRun.Outcome { completed = true };
                outcome.blocked.Add("A.prefab/Socket");
                outcome.skipped.Add("Packages/p/Socket");
                outcome.broken.Add("B.prefab/Broken");

                var message = PrefabMigration.Message(outcome);

                Assert.That(message, Does.StartWith(SpsLocalization.Get("prefabMigration.result.aborted", 1)));
                Assert.That(message, Does.Contain(SpsLocalization.Get("prefabMigration.result.skipped", 1)));
                Assert.That(message, Does.Contain(SpsLocalization.Get("prefabMigration.result.broken", 1)));
            } finally {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            }
        }

        [Test]
        public void ACancelledRunHasNothingToShow() {
            Assert.That(PrefabMigration.Message(new PrefabMigrationRun.Outcome { refused = "" }), Is.Null.Or.Empty);
        }

        [Test]
        public void ASceneUnderAssetsIsWritable() {
            Assert.That(PrefabMigration.IsWritableScene("Assets/x.unity"), Is.True);
        }

        [Test]
        public void OnlyWritableScenesThatAreNotLoadedGetOpened() {
            var opened = PrefabMigration.ScenesToOpen(
                new[] { "Assets/A.unity", "Assets/B.unity", "Packages/C/C.unity" },
                new[] { "Assets/A.unity" },
                path => path != "Packages/C/C.unity");

            Assert.That(opened, Is.EqualTo(new[] { "Assets/B.unity" }));
        }
    }
}
