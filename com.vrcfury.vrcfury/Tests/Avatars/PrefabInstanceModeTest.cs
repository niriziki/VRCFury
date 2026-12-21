using System;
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
                var differ = typeof(PrefabMigrationRun).GetMethod("ManagedReferencesDiffer", BindingFlags.Static | BindingFlags.NonPublic);

                Assert.That(differ.Invoke(null, new object[] { copy, source }), Is.False);

                ((ObjectToggleAction)copy.activeActions.actions[0]).obj = instance.transform.Find("Other").gameObject;
                Assert.That(differ.Invoke(null, new object[] { copy, source }), Is.True);
            } finally {
                if (instance != null) Object.DestroyImmediate(instance);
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
        public void OnlyWritableScenesThatAreNotLoadedGetOpened() {
            var opened = PrefabMigration.ScenesToOpen(
                new[] { "Assets/A.unity", "Assets/B.unity", "Packages/C/C.unity" },
                new[] { "Assets/A.unity" },
                path => path != "Packages/C/C.unity");

            Assert.That(opened, Is.EqualTo(new[] { "Assets/B.unity" }));
        }
    }
}
