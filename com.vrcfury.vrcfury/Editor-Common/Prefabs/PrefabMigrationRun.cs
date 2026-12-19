using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VF.Component;
using VF.Inspector;
using VF.Upgradeable;
using VF.Utils;
using Object = UnityEngine.Object;

namespace VF.Prefabs {
    internal static class PrefabMigrationRun {
        internal class Item {
            public VRCFuryComponent target;
            public VRCFuryComponent upgraded;
            public GameObject scratch;
            public bool isInstance;
        }

        internal class Survey : IDisposable {
            public readonly List<Item> items = new List<Item>();
            public readonly List<string> blocked = new List<string>();
            public readonly List<string> skipped = new List<string>();
            public readonly List<string> broken = new List<string>();
            public int leftOut;

            public List<string> Files() {
                return items.Select(i => {
                    var path = AssetDatabase.GetAssetPath(i.target);
                    return string.IsNullOrEmpty(path) ? i.target.gameObject.scene.path : path;
                }).Distinct().ToList();
            }

            public void Dispose() {
                foreach (var item in items) {
                    if (item.scratch != null) Object.DestroyImmediate(item.scratch);
                }
            }
        }

        internal static Survey Plan() {
            var survey = new Survey();
            try {
                var all = BulkUpgradeUtils.FindAll<VRCFuryComponent>().Where(c => c != null).ToList();
                survey.broken.AddRange(all.Where(c => c.IsBroken()).Select(Describe));
                var targets = all.Where(c => !c.IsBroken() && !PrefabInstanceMode.IsUpToDate(c)).ToList();
                var plans = survey.items;
                var blocked = survey.blocked;
                var blockedGroups = new HashSet<object>();
                var planned = new List<VRCFuryComponent>();

                foreach (var target in targets) {
                    PrefabMigration.Progress(0.4f + plans.Count / (float)targets.Count * 0.3f, "progress.planning");
                    /*
                     * Nothing can be written to a read-only package, but its instances still can be, and they are
                     * what the user actually works with. Leaving the source behind means an instance ends up holding
                     * the whole migration as overrides, which is worse than inheriting it but better than a project
                     * that can never be migrated at all.
                     */
                    if (PrefabUtility.IsPartOfPrefabAsset(target) && PrefabUtility.IsPartOfImmutablePrefab(target)) {
                        survey.skipped.Add(Describe(target));
                        continue;
                    }
                    planned.Add(target);
                    GameObject scratch = null;
                    VRCFuryComponent upgraded = null;
                    try {
                        upgraded = VRCFuryComponentEditor.CreateUpgradedClone(target, out scratch);
                    } catch (Exception e) {
                        blocked.Add($"{Describe(target)}: " + SpsLocalization.Get("prefabMigration.blocked.failed", e.Message));
                        blockedGroups.Add(MigrationGroupKey(target));
                        continue;
                    }
                    plans.Add(new Item {
                        target = target,
                        upgraded = upgraded,
                        scratch = scratch,
                        isInstance = PrefabUtility.IsPartOfPrefabInstance(target)
                    });
                }

                var planByTarget = new Dictionary<VRCFuryComponent, Item>();
                foreach (var plan in plans) planByTarget[plan.target] = plan;

                foreach (var plan in plans.Where(p => p.isInstance)) {
                    if (plan.upgraded == null || plan.scratch.GetComponents<VRCFuryComponent>().Length != 1) {
                        blocked.Add($"{Describe(plan.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.componentCount"));
                        blockedGroups.Add(MigrationGroupKey(plan.target));
                        continue;
                    }
                    var source = GetSource(plan.target);
                    if (source == null) continue;
                    var sourceState = planByTarget.TryGetValue(source, out var sourcePlan)
                        ? (Object)sourcePlan.upgraded
                        : source;
                    if (sourceState == null) {
                        blocked.Add($"{Describe(plan.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.componentCount"));
                        blockedGroups.Add(MigrationGroupKey(plan.target));
                        continue;
                    }
                    if (ManagedReferencesDiffer(plan.upgraded, sourceState)) {
                        blocked.Add($"{Describe(plan.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.managedReference"));
                        blockedGroups.Add(MigrationGroupKey(plan.target));
                    }
                }

                /*
                 * An instance's overrides are only meaningful against the source they were written for, so a migration
                 * group is migrated whole or not at all.
                 */
                survey.leftOut = planned.Count(t => blockedGroups.Contains(MigrationGroupKey(t)));
                foreach (var plan in plans.Where(p => blockedGroups.Contains(MigrationGroupKey(p.target))).ToList()) {
                    if (plan.scratch != null) Object.DestroyImmediate(plan.scratch);
                    plans.Remove(plan);
                }
                return survey;
            } catch {
                survey.Dispose();
                throw;
            }
        }

        internal static void Write(Survey survey) {
            var plans = survey.items;
            var written = 0;
            foreach (var plan in plans.OrderBy(p => SourceDepth(p.target))) {
                PrefabMigration.Progress(0.7f + written++ / (float)plans.Count * 0.3f, "progress.writing");
                if (plan.isInstance) {
                    UnitySerializationUtils.CloneSerializable(plan.upgraded, plan.target);
                } else {
                    IUpgradeableUtility.UpgradeRecursive(plan.target);
                }
                if (plan.target != null) plan.target.Dirty();
                if (plan.isInstance && plan.target != null) DropActionOverrides(plan.target);
            }
        }

        /**
         * Copying a component onto an instance re-creates its actions, and unity then records every field of each one
         * as an override, which cuts the instance off from later edits to the action in its source.
         */
        private static void DropActionOverrides(VRCFuryComponent instance) {
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(instance);
            if (root == null) return;
            var source = GetSource(instance);
            var all = PrefabUtility.GetPropertyModifications(root);
            if (source == null || all == null) return;
            using (var so = new SerializedObject(instance)) {
                var kept = all.Where(m => m.target != source
                                          || !(m.propertyPath.StartsWith("managedReferences[")
                                               || so.FindProperty(m.propertyPath)?.propertyType
                                               == SerializedPropertyType.ManagedReference))
                    .ToArray();
                if (kept.Length != all.Length) PrefabUtility.SetPropertyModifications(root, kept);
            }
        }

        internal static object MigrationGroupKey(Object o) {
            var originalSource = o;
            for (var s = GetSource(originalSource); s != null; s = GetSource(originalSource)) originalSource = s;
            var path = AssetDatabase.GetAssetPath(originalSource);
            return string.IsNullOrEmpty(path) ? (object)originalSource : path;
        }

        /**
         * A prefab override is recorded against the instance's immediate source, so every source has to be migrated
         * before anything that inherits from it.
         */
        private static int SourceDepth(Object o) {
            var depth = 0;
            for (var i = GetSource(o); i != null; i = GetSource(i)) depth++;
            return depth;
        }

        private static T GetSource<T>(T o) where T : Object {
            try {
                return PrefabUtility.GetCorrespondingObjectFromSource(o);
            } catch (Exception) {
                return null;
            }
        }

        /**
         * Unity has no way to express a [SerializeReference] value as a prefab override, so if the instance and its
         * source do not agree on one after migrating, the instance's version cannot be stored anywhere.
         */
        private static bool ManagedReferencesDiffer(Object a, Object b) {
            var soA = new SerializedObject(a);
            var soB = new SerializedObject(b);
            var pathsA = ManagedReferencePaths(soA);
            var pathsB = ManagedReferencePaths(soB);
            if (!pathsA.SetEquals(pathsB)) return true;
            return pathsA.Any(path => ValueDiffers(soA.FindProperty(path), soB.FindProperty(path)));
        }

        /**
         * An action that points at another object of the same prefab holds the instance's copy of that object on
         * the instance and the asset's on the source. That is the same value, and unity stores no override for it.
         */
        private static bool ValueDiffers(SerializedProperty instance, SerializedProperty source) {
            if (SerializedProperty.DataEquals(instance, source)) return false;
            if (instance.propertyType == SerializedPropertyType.ObjectReference) {
                var target = instance.objectReferenceValue;
                return target == null || GetSource(target) != source.objectReferenceValue;
            }
            if (instance.propertyType == SerializedPropertyType.ManagedReference
                && instance.managedReferenceFullTypename != source.managedReferenceFullTypename) return true;
            // Whatever differs inside a compound value is found again on one of its own paths.
            return instance.propertyType == SerializedPropertyType.String || !instance.hasChildren;
        }

        /**
         * Collected per object rather than compared side by side, because the two differ freely outside the managed
         * references -- an instance is allowed to override the length of an ordinary list, and walking both in
         * lockstep would read that as a mismatch.
         */
        private static HashSet<string> ManagedReferencePaths(SerializedObject so) {
            var paths = new HashSet<string>();
            var it = so.GetIterator();
            var managedRefDepth = -1;
            var enterChildren = true;
            while (it.Next(enterChildren)) {
                enterChildren = it.propertyType != SerializedPropertyType.String
                                && it.propertyType != SerializedPropertyType.ObjectReference;
                if (managedRefDepth >= 0 && it.depth <= managedRefDepth) managedRefDepth = -1;
                if (it.propertyType == SerializedPropertyType.ManagedReference && managedRefDepth < 0) {
                    managedRefDepth = it.depth;
                }
                if (managedRefDepth >= 0) paths.Add(it.propertyPath);
            }
            return paths;
        }

        private static string Describe(VRCFuryComponent c) {
            var path = AssetDatabase.GetAssetPath(c);
            if (string.IsNullOrEmpty(path)) path = c.gameObject.scene.path;
            return $"{c.GetType().Name} on {c.owner().GetPath()} ({path})";
        }
    }
}
