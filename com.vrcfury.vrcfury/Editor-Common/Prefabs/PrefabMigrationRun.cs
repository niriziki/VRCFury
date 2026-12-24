using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using nadena.dev.ndmf.preview;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VF.Component;
using VF.Inspector;
using VF.Model;
using VF.Upgradeable;
using VF.Utils;
using Object = UnityEngine.Object;

namespace VF.Prefabs {
    internal static class PrefabMigrationRun {
        /**
         * An item that is not to be migrated is an up-to-date instance of a source that is. Its overrides have to be
         * recorded again, or it takes over what the migration writes to its source.
         */
        internal class Item {
            public VRCFuryComponent target;
            public VRCFuryComponent upgraded;
            public GameObject scratch;
            public bool isInstance;
            public bool migrate;
            public bool ownActions;
        }

        internal class Survey : IDisposable {
            public readonly List<Item> items = new List<Item>();
            public readonly List<VRCFuryComponent> kept = new List<VRCFuryComponent>();
            public int Migrating => items.Count(i => i.migrate);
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

        internal enum Stage { Written, Saved }

        internal class Outcome {
            public string refused;
            public bool completed;
            public bool restored;
            public int written;
            public int leftOut;
            public List<string> mismatched = new List<string>();
            public List<string> blocked = new List<string>();
            public List<string> skipped = new List<string>();
            public List<string> broken = new List<string>();
            public Exception error;
        }

        private class Expected {
            public GlobalObjectId id;
            public string where;
            public string value;
            public bool isItem;
        }

        /**
         * Unity can drop a write on the way to disk without any error (a prefab that is not saved yet when its source
         * is saved gets re-imported from its old file), and writing one component can alter another. So every
         * component the survey found is looked up again after saving, and compared with what it was meant to become, or
         * with what it was if the run does not write it. Anything short of a full match puts every file back, since a
         * scene file is shared by several migration groups and cannot be put back for one of them alone.
         */
        internal static Outcome Execute(Survey survey, SceneSetup[] before, Action<Stage> probe = null) {
            var outcome = new Outcome {
                leftOut = survey.leftOut,
                blocked = survey.blocked.ToList(),
                skipped = survey.skipped.ToList(),
                broken = survey.broken.ToList()
            };
            if (survey.items.Count == 0) {
                outcome.completed = true;
                return outcome;
            }

            List<Expected> expected;
            List<string> files;
            try {
                expected = Expectations(survey);
                files = survey.Files();
                PrefabMigrationTemporaryCopy.Create(files);
            } catch (Exception e) {
                Debug.LogException(e);
                // A copy that refused to replace one left by an earlier run is not ours to remove.
                if (!PrefabMigrationTemporaryCopy.Pending) PrefabMigrationTemporaryCopy.TryDiscard();
                outcome.error = e;
                outcome.refused = SpsLocalization.Get("prefabMigration.result.notStarted");
                return outcome;
            }

            var mismatched = new List<string>();
            var unsaved = new List<string>();
            try {
                VRCFuryAssetDatabase.WithAssetEditing(() => {
                    Write(survey);
                    outcome.written = survey.Migrating;
                    probe?.Invoke(Stage.Written);
                    PrefabMigration.Progress(1, "progress.saving");
                    foreach (var file in files.Where(f => !f.EndsWith(".unity"))) {
                        AssetDatabase.SaveAssetIfDirty(AssetDatabase.GUIDFromAssetPath(file));
                    }
                });
                SaveScenes(files);
                probe?.Invoke(Stage.Saved);
                PrefabMigration.Progress(1, "progress.verifying");
                foreach (var file in files.Where(f => !f.EndsWith(".unity"))) {
                    AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceUpdate);
                }

                var scenes = files.Where(f => f.EndsWith(".unity")).ToList();
                unsaved.AddRange(scenes.Where(f => SceneManager.GetSceneByPath(f).isDirty));
                if (unsaved.Count == 0) ReloadScenes(scenes);

                var found = new Object[expected.Count];
                GlobalObjectId.GlobalObjectIdentifiersToObjectsSlow(expected.Select(e => e.id).ToArray(), found);
                for (var i = 0; i < found.Length; i++) {
                    var e = expected[i];
                    var now = found[i];
                    if (Matches(e, now, mismatched) && e.isItem && now != null && EditorUtility.IsPersistent(now) && EditorUtility.IsDirty(now)) {
                        unsaved.Add(e.where);
                    }
                }
            } catch (Exception e) {
                outcome.error = e;
            }
            outcome.mismatched.AddRange(mismatched.Concat(unsaved));

            if (outcome.error == null && outcome.mismatched.Count == 0) {
                PrefabMigrationTemporaryCopy.TryDiscard();
                outcome.completed = true;
                return outcome;
            }
            if (outcome.error != null) Debug.LogException(outcome.error);
            if (mismatched.Count > 0) {
                Debug.LogError(SpsLocalization.Get("prefabMigration.log.mismatched") + "\n" + string.Join("\n", mismatched));
            }
            if (unsaved.Count > 0) {
                Debug.LogError(SpsLocalization.Get("prefabMigration.log.unsaved") + "\n" + string.Join("\n", unsaved));
            }
            outcome.restored = PrefabMigrationTemporaryCopy.Restore(before);
            return outcome;
        }

        /** A component that cannot be found again by its id could not be verified, so the run must not start with one. */
        private static List<Expected> Expectations(Survey survey) {
            var targets = survey.items.Select(i => i.target).Concat(survey.kept).ToArray();
            var ids = new GlobalObjectId[targets.Length];
            var found = new Object[targets.Length];
            GlobalObjectId.GetGlobalObjectIdsSlow(targets, ids);
            GlobalObjectId.GlobalObjectIdentifiersToObjectsSlow(ids, found);
            return targets.Select((target, i) => {
                if (ids[i].targetObjectId == 0 || found[i] != target) {
                    throw new InvalidOperationException("Could not find this component again by its id: " + Where(target));
                }
                var isItem = i < survey.items.Count;
                var value = isItem ? survey.items[i].upgraded : target;
                return new Expected {
                    id = ids[i],
                    where = Where(target),
                    value = value == null ? null : Describe(value),
                    isItem = isItem
                };
            }).ToList();
        }

        /**
         * Saving anything beyond the files the run rewrites would put the user's other unsaved work on disk, where
         * putting the files back cannot reach it. Saving a scene also saves every dirty asset, so the other assets
         * do not count as dirty while the scenes are saved. The scenes are saved outside asset editing: unity takes a
         * scene saved while asset editing is held open for one that changed behind its back, and asks the user
         * whether to reload it.
         */
        private static void SaveScenes(List<string> files) {
            var scenes = files.Where(f => f.EndsWith(".unity")).ToList();
            if (scenes.Count == 0) return;
            var others = Resources.FindObjectsOfTypeAll<Object>()
                .Where(o => EditorUtility.IsDirty(o) && EditorUtility.IsPersistent(o) && !files.Contains(AssetDatabase.GetAssetPath(o)))
                .ToList();
            try {
                foreach (var o in others) EditorUtility.ClearDirty(o);
                foreach (var file in scenes) {
                    if (!EditorSceneManager.SaveScene(SceneManager.GetSceneByPath(file))) {
                        throw new System.IO.IOException("Could not save " + file);
                    }
                }
            } finally {
                foreach (var o in others.Where(o => o != null)) EditorUtility.SetDirty(o);
            }
        }

        private static bool Matches(Expected expected, Object now, List<string> mismatched) {
            var actual = now == null ? null : Describe(now);
            if (actual == expected.value) return true;
            mismatched.Add(expected.where + "\n    " + FirstDifference(expected.value, actual));
            return false;
        }

        private static string FirstDifference(string expected, string actual) {
            if (expected == null || actual == null) {
                return (expected?.Split('\n')[0] ?? "not found") + " -> " + (actual?.Split('\n')[0] ?? "not found");
            }
            var e = expected.Split('\n');
            var a = actual.Split('\n');
            var i = 0;
            while (i < e.Length && i < a.Length && e[i] == a[i]) i++;
            return (i < e.Length ? e[i] : "not found") + " -> " + (i < a.Length ? a[i] : "not found");
        }

        /**
         * A scene in memory can hold what was written even when its file does not, so the rewritten scenes are read
         * back from disk in place.
         */
        private static void ReloadScenes(List<string> paths) {
            if (!WithScenesUnloaded(paths, paths, () => {})) {
                throw new InvalidOperationException("Could not load every rewritten scene again to read it back");
            }
        }

        /**
         * Runs `body` while the scenes in `unload` are not loaded, so that their files can be replaced, then loads the
         * scenes in `load`. Other scenes are left as they are, unsaved work included. Unity keeps at least one scene
         * loaded, so an empty one stands in while no other is. The active scene stays the same, unless `active` names
         * another one. Returns whether every scene in `load` is loaded again.
         */
        internal static bool WithScenesUnloaded(List<string> unload, List<string> load, Action body, string active = null) {
            bool AnyLoadedExcept(Func<Scene, bool> except) => Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Any(s => s.isLoaded && !except(s) && !NDMFPreviewSceneManager.IsPreviewScene(s));

            // An untitled scene has no path to find it by, and a scene that is loaded again can have a new handle.
            var activeScene = SceneManager.GetActiveScene();
            var activePath = activeScene.path;
            var standIn = default(Scene);
            if (!AnyLoadedExcept(s => unload.Contains(s.path))) {
                standIn = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }
            try {
                foreach (var path in unload) {
                    if (!EditorSceneManager.CloseScene(SceneManager.GetSceneByPath(path), false)) {
                        throw new InvalidOperationException("Could not unload " + path + " to read it back");
                    }
                }
                body();
            } finally {
                foreach (var path in load.Where(p => !SceneManager.GetSceneByPath(p).isLoaded)) {
                    try {
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    } catch (Exception e) {
                        Debug.LogException(e);
                    }
                }
                if (standIn.IsValid() && AnyLoadedExcept(s => s == standIn)) EditorSceneManager.CloseScene(standIn, true);

                var scene = string.IsNullOrEmpty(active) ? default : SceneManager.GetSceneByPath(active);
                if (!scene.isLoaded) scene = activeScene.isLoaded ? activeScene : SceneManager.GetSceneByPath(activePath);
                if (scene.isLoaded) SceneManager.SetActiveScene(scene);
            }
            return load.All(p => SceneManager.GetSceneByPath(p).isLoaded);
        }

        /**
         * An object of a scene that was never saved has no id, so it is told by where it sits: the sibling index of its
         * GameObject and of each parent, and for a component its index among the components of its type.
         */
        private static string Position(Object o) {
            var go = o as GameObject ?? (o as UnityEngine.Component)?.gameObject;
            if (go == null || !go.scene.IsValid()) return null;
            var indices = new List<int>();
            for (var t = go.transform; t != null; t = t.parent) indices.Insert(0, t.GetSiblingIndex());
            var position = string.Join("/", indices);
            if (o is UnityEngine.Component c) {
                position += "#" + go.GetComponents<UnityEngine.Component>().Where(x => x != null && x.GetType() == c.GetType()).ToList().IndexOf(c)
                            + "#" + c.GetType().FullName;
            }
            return position;
        }


        internal static Survey Plan() {
            var survey = new Survey();
            try {
                var all = BulkUpgradeUtils.FindAll<VRCFuryComponent>().Where(c => c != null).ToList();
                var broken = new HashSet<VRCFuryComponent>(all.Where(c => c.IsBroken()));
                survey.broken.AddRange(broken.Select(Where));
                var inventory = all.Where(c => !(c is VRCFury) && IsStoredInAFile(c)).ToList();
                var items = survey.items;
                var blocked = survey.blocked;
                var blockedGroups = new HashSet<object>();
                var upToDate = new List<VRCFuryComponent>();
                var toMigrate = new HashSet<VRCFuryComponent>();

                foreach (var c in inventory) {
                    if (broken.Contains(c)) {
                        // Its values cannot be read, so the migration group cannot be migrated without losing them.
                        blocked.Add($"{Where(c)}: " + SpsLocalization.Get("prefabMigration.blocked.broken"));
                        blockedGroups.Add(MigrationGroupKey(c));
                    } else if (PrefabInstanceMode.IsUpToDate(c)) {
                        upToDate.Add(c);
                    } else if (IsWritable(c)) {
                        toMigrate.Add(c);
                    } else {
                        survey.skipped.Add(Where(c));
                    }
                }

                var targets = toMigrate.Concat(upToDate.Where(c => IsWritable(c) && HasSourceIn(c, toMigrate))).ToList();
                foreach (var target in targets) {
                    PrefabMigration.Progress(0.4f + items.Count / (float)targets.Count * 0.3f, "progress.planning");
                    GameObject scratch = null;
                    VRCFuryComponent upgraded = null;
                    try {
                        upgraded = VRCFuryComponentEditor.CreateUpgradedClone(target, out scratch);
                    } catch (Exception e) {
                        blocked.Add($"{Where(target)}: " + SpsLocalization.Get("prefabMigration.blocked.failed", e.Message));
                        blockedGroups.Add(MigrationGroupKey(target));
                        continue;
                    }
                    items.Add(new Item {
                        target = target,
                        upgraded = upgraded,
                        scratch = scratch,
                        isInstance = PrefabUtility.IsPartOfPrefabInstance(target),
                        migrate = toMigrate.Contains(target)
                    });
                }

                var itemByTarget = new Dictionary<VRCFuryComponent, Item>();
                foreach (var item in items) itemByTarget[item.target] = item;

                foreach (var item in items.Where(p => p.isInstance)) {
                    if (item.upgraded == null || item.scratch.GetComponents<VRCFuryComponent>().Length != 1) {
                        blocked.Add($"{Where(item.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.componentCount"));
                        blockedGroups.Add(MigrationGroupKey(item.target));
                        continue;
                    }
                    var source = GetSource(item.target);
                    if (source == null) continue;
                    var sourceState = itemByTarget.TryGetValue(source, out var sourceItem) ? sourceItem.upgraded : source;
                    if (sourceState == null) {
                        blocked.Add($"{Where(item.target)}: "
                                    + SpsLocalization.Get("prefabMigration.blocked.componentCount"));
                        blockedGroups.Add(MigrationGroupKey(item.target));
                        continue;
                    }
                    item.ownActions = ActionsDiffer(item.target, item.upgraded, sourceState);
                }

                /*
                 * An instance's overrides are only meaningful against the source they were written for, so a migration
                 * group is migrated whole or not at all.
                 */
                survey.leftOut = toMigrate.Count(t => blockedGroups.Contains(MigrationGroupKey(t)));
                foreach (var item in items.Where(p => blockedGroups.Contains(MigrationGroupKey(p.target))).ToList()) {
                    if (item.scratch != null) Object.DestroyImmediate(item.scratch);
                    items.Remove(item);
                }
                survey.kept.AddRange(inventory.Except(items.Select(i => i.target)));
                return survey;
            } catch {
                survey.Dispose();
                throw;
            }
        }

        /** The Inspector of a locked component keeps an upgraded clone of it hidden in the scene, which is never saved. */
        private static bool IsStoredInAFile(VRCFuryComponent c) {
            if (EditorUtility.IsPersistent(c)) return true;
            var scene = c.gameObject.scene;
            if (string.IsNullOrEmpty(scene.path) || NDMFPreviewSceneManager.IsPreviewScene(scene)) return false;
            for (var t = c.transform; t != null; t = t.parent) {
                if ((t.gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0) return false;
            }
            return true;
        }

        /**
         * Nothing can be written to a read-only package, but its instances still can be, and they are what the user
         * actually works with. Leaving the source behind means an instance ends up holding the whole migration as
         * overrides, which is worse than inheriting it but better than a project that can never be migrated at all.
         * A scene loaded from such a package cannot be saved either.
         */
        private static bool IsWritable(VRCFuryComponent c) {
            return PrefabUtility.IsPartOfPrefabAsset(c)
                ? !PrefabUtility.IsPartOfImmutablePrefab(c)
                : PrefabMigration.IsWritableScene(c.gameObject.scene.path);
        }

        private static bool HasSourceIn(VRCFuryComponent c, HashSet<VRCFuryComponent> set) {
            for (var s = GetSource(c); s != null; s = GetSource(s)) {
                if (set.Contains(s)) return true;
            }
            return false;
        }

        /**
         * Upstream's automatic upgrade migrates a prefab asset on its own, which drops whatever its instances override.
         * Instances inside a read-only package are left out: they cannot be reverted, and nothing the user does here
         * changes them.
         */
        internal static List<string> InstanceOverrides() {
            return BulkUpgradeUtils.FindAll<VRCFuryComponent>()
                .Where(c => c != null && !(c is VRCFury) && PrefabUtility.IsPartOfPrefabInstance(c)
                            && !(PrefabUtility.IsPartOfPrefabAsset(c) && PrefabUtility.IsPartOfImmutablePrefab(c)))
                .Where(c => {
                    var source = GetSource(c);
                    var root = PrefabUtility.GetOutermostPrefabInstanceRoot(c);
                    if (source == null || root == null) return false;
                    return (PrefabUtility.GetPropertyModifications(root) ?? new PropertyModification[0])
                        .Any(m => m.target == source && !m.propertyPath.StartsWith("m_"));
                })
                .Select(Where)
                .ToList();
        }

        internal static void Write(Survey survey) {
            var items = survey.items;
            var written = 0;
            foreach (var item in items.OrderBy(i => SourceDepth(i.target))) {
                PrefabMigration.Progress(0.7f + written++ / (float)items.Count * 0.3f, "progress.writing");
                if (item.migrate || item.ownActions) {
                    if (item.isInstance) UnitySerializationUtils.CloneSerializable(item.upgraded, item.target);
                    else IUpgradeableUtility.UpgradeRecursive(item.target);
                }
                if (item.target != null) item.target.Dirty();
                if (item.isInstance && !item.ownActions && item.target != null) DropActionOverrides(item.target);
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
            return PrefabUtility.GetCorrespondingObjectFromSource(o);
        }

        /**
         * Whether the actions the instance is meant to have are other than those it gets from its source. If so it is
         * given all of them as its own: an override that points at an action of the source leaves the instance
         * unreadable once that action is deleted from the source.
         */
        internal static bool ActionsDiffer(VRCFuryComponent target, Object planned, Object sourceState) {
            using (var instance = new SerializedObject(planned))
            using (var source = new SerializedObject(sourceState)) {
                var paths = ManagedReferencePaths(instance);
                return !paths.SetEquals(ManagedReferencePaths(source))
                       || paths.Any(path => ValueDiffers(target, instance.FindProperty(path), source.FindProperty(path)));
            }
        }

        /**
         * An action that points at another object of the same prefab holds the instance's copy of that object on
         * the instance and the asset's on the source, and nothing if the instance has deleted its copy. That is the
         * same value, and unity stores no override for it.
         */
        private static bool ValueDiffers(VRCFuryComponent target, SerializedProperty instance, SerializedProperty source) {
            if (SerializedProperty.DataEquals(instance, source)) return false;
            if (IsIdOfReference(instance)) {
                return Referenced(Sibling(instance, "objRef")) == null && Referenced(Sibling(source, "objRef")) == null;
            }
            if (instance.propertyType == SerializedPropertyType.ObjectReference) {
                var own = Referenced(instance);
                var inherited = Referenced(source);
                if (own == inherited) return false;
                if (own != null) return inherited == null || GetSource(own) != inherited;
                return !IsInsidePrefab(inherited) || CounterpartExists(target, inherited);
            }
            if (instance.propertyType == SerializedPropertyType.ManagedReference
                && instance.managedReferenceFullTypename != source.managedReferenceFullTypename) return true;
            // Whatever differs inside a compound value is found again on one of its own paths.
            return instance.propertyType == SerializedPropertyType.String || !instance.hasChildren;
        }

        private static bool IsInsidePrefab(Object o) {
            return (o is GameObject || o is UnityEngine.Component) && PrefabUtility.IsPartOfPrefabAsset(o);
        }

        private static bool CounterpartExists(VRCFuryComponent target, Object source) {
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(target);
            return root != null && root.GetComponentsInChildren<Transform>(true)
                .SelectMany(t => t.GetComponents<UnityEngine.Component>().Where(c => c != null).Cast<Object>().Append(t.gameObject))
                .Any(o => GetSource(o) == source);
        }

        /**
         * A GuidWrapper keeps an id next to its reference, which holds the path of the asset. Upstream makes the id from
         * the reference, or the reference from the id when there is none. So the asset is the value: the id differs for
         * the same asset once the asset has been moved.
         */
        private static bool IsIdOfReference(SerializedProperty prop) {
            return prop.propertyType == SerializedPropertyType.String && prop.name == "id" && Sibling(prop, "objRef") != null;
        }

        private static Object Referenced(SerializedProperty prop) {
            if (prop.objectReferenceValue != null || prop.name != "objRef") return prop.objectReferenceValue;
            var id = Sibling(prop, "id")?.stringValue;
            return string.IsNullOrEmpty(id) ? null : VrcfObjectId.IdToObject<Object>(id);
        }

        private static SerializedProperty Sibling(SerializedProperty prop, string name) {
            return prop.serializedObject.FindProperty(prop.propertyPath.Substring(0, prop.propertyPath.Length - prop.name.Length) + name);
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

        private static string Where(VRCFuryComponent c) {
            var path = AssetDatabase.GetAssetPath(c);
            if (string.IsNullOrEmpty(path)) path = c.gameObject.scene.path;
            return $"{c.GetType().Name} on {c.owner().GetPath()} ({path})";
        }

        /** Unity's own fields are left out, since they always differ between a component and its upgraded clone. */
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
                    if (IsIdOfReference(it) && Referenced(Sibling(it, "objRef")) != null) continue;
                    if (it.propertyType == SerializedPropertyType.ManagedReference) {
                        lines.Add(it.propertyPath + " = <" + it.managedReferenceFullTypename + ">");
                    } else if (it.propertyType == SerializedPropertyType.ObjectReference) {
                        lines.Add(it.propertyPath + " = " + Identity(Referenced(it)));
                    } else if (it.propertyType == SerializedPropertyType.String || !it.hasChildren) {
                        lines.Add(it.propertyPath + " = " + Text(it.boxedValue));
                    }
                }
            }
            return string.Join("\n", lines);
        }

        /** A name and a type can be shared by another object that a broken reference fell back to. */
        private static string Identity(Object o) {
            if (o == null) return "null";
            var type = " <" + o.GetType().Name + ">";
            if (EditorUtility.IsPersistent(o) && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out var guid, out long fileId)) {
                return guid + ":" + fileId + type;
            }
            // The id of an object of a saved scene stays the same when the scene is read back from its file.
            var id = GlobalObjectId.GetGlobalObjectIdSlow(o);
            if (id.targetObjectId != 0) return id + type;
            return (Position(o) ?? o.name) + type;
        }

        private static string Text(object value) {
            switch (value) {
                case float f: return f.ToString("R", CultureInfo.InvariantCulture);
                case double d: return d.ToString("R", CultureInfo.InvariantCulture);
                default: return value?.ToString();
            }
        }
    }
}
