using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VF.Component;
using VF.Model.StateAction;
using VF.Prefabs;
using Object = UnityEngine.Object;

namespace VF.Tests {
    [Category("VRCFury")]
    public class PrefabInstanceModeTest {
        /**
         * A migration flag is a private serialized bool that a new component starts with set.
         * A flag that upstream adds later fails here until PrefabInstanceMode knows it.
         */
        [Test]
        public void AComponentThatStillOwesAFlagMigrationIsNotUpToDate() {
            var checkedFlags = 0;
            foreach (var type in TypeCache.GetTypesDerivedFrom<VRCFuryComponent>().Where(t => !t.IsAbstract)) {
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
            Assert.That(checkedFlags, Is.GreaterThanOrEqualTo(3), "the flags were not found");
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
    }
}
