using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Nrzk.SpsMigrator.Copy;
using Nrzk.SpsMigrator.Reflection;

namespace Nrzk.SpsMigrator.Convert {
    /// <summary>
    /// SPSNDMF's menu placement components have no VRCFury counterpart. On the way to VRCFury,
    /// SPS Menus survives only as the Path Override of SPS Options, and the components that place
    /// single items are left where they are. Used by the manual migrator window, after
    /// SpsOptionsConverter has carried SPS Options over.
    /// </summary>
    internal static class SpsMenusConverter {
        private const BindingFlags FieldFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        public static void Plan(GameObject root, ConversionPlan plan) {
            if (PackageBinding.SpsMenusConvertible) {
                var first = true;
                foreach (var src in root.GetComponentsInChildren(PackageBinding.SpsNdmfSpsMenusType, true)) {
                    var entry = new ConversionEntry {
                        Target = src.gameObject,
                        SourceTypeName = PackageBinding.SpsNdmfSpsMenusType.FullName,
                        TargetDescription = PackageBinding.VrcfSpsOptionsType.FullName + ".menuPath",
                    };
                    if (!first) {
                        entry.Outcome = ConversionOutcome.Skipped;
                        entry.Reason = "only the first SPS Menus is converted";
                    } else {
                        entry.Outcome = ConversionOutcome.Converted;
                    }
                    first = false;
                    plan.Entries.Add(entry);
                }
            }
            foreach (var type in new[] { PackageBinding.SpsNdmfSocketMenuItemType, PackageBinding.SpsNdmfModeMenuItemType }) {
                if (type == null) continue;
                foreach (var src in root.GetComponentsInChildren(type, true)) {
                    plan.Entries.Add(new ConversionEntry {
                        Target = src.gameObject,
                        SourceTypeName = type.FullName,
                        TargetDescription = "(nothing)",
                        Outcome = ConversionOutcome.Skipped,
                        Reason = "no VRCFury counterpart; left as is",
                    });
                }
            }
        }

        public static void Execute(GameObject root, ConversionPlan plan, IConversionOps ops) {
            if (!PackageBinding.SpsMenusConvertible) return;
            // Plan marked every SPS Menus after the first as skipped.
            var src = root.GetComponentsInChildren(PackageBinding.SpsNdmfSpsMenusType, true).FirstOrDefault();
            if (src == null) return;
            var entry = plan.Entries.Find(e =>
                e.Target == src.gameObject && e.SourceTypeName == PackageBinding.SpsNdmfSpsMenusType.FullName);
            if (entry == null || entry.Outcome == ConversionOutcome.Skipped) return;
            ExecuteToPathOverride(root, src, entry, ops);
        }

        private static void ExecuteToPathOverride(GameObject root, Component srcMenus, ConversionEntry entry, IConversionOps ops) {
            var go = srcMenus.gameObject;
            var createParent = GetField(srcMenus, "createParentMenu") is bool b && b;
            var container = FindSpsOptionsContainers(root).FirstOrDefault();
            var options = container != null ? GetField(container, "content") : null;
            // With a Path Override, SPSNDMF was not using this SPS Menus either.
            var inUse = string.IsNullOrWhiteSpace(GetField(options, "menuPath") as string);

            if (inUse && createParent) {
                if (container == null) {
                    container = ops.AddComponent(root, PackageBinding.VrcfVrcFuryType);
                    options = Activator.CreateInstance(PackageBinding.VrcfSpsOptionsType);
                    SetField(container, "content", options);
                } else {
                    ops.RecordChange(container);
                }
                SetField(options, "menuPath", go.name);
            }
            if (inUse && !createParent) {
                entry.Warnings.Add(new CopyWarning(
                    go.name,
                    "the items were placed without a folder, which VRCFury cannot do;" +
                    " they will be in the SPS folder"));
            }
            if (inUse && go.transform.parent != null && PackageBinding.MaMenuSourceType != null
                && go.transform.parent.GetComponent(PackageBinding.MaMenuSourceType) != null) {
                entry.Warnings.Add(new CopyWarning(
                    go.name,
                    "menu position inside the menu tree cannot be converted to menuPath;" +
                    " review the SpsOptions menuPath manually"));
            }

            if (OnlyHasSpsMenusAndInstaller(go)) {
                ops.Destroy(go);
            } else {
                entry.Warnings.Add(new CopyWarning(
                    go.name,
                    "object kept because it has other components or children; removed only the SPS Menus component"));
                ops.Destroy(srcMenus);
            }
        }

        private static bool OnlyHasSpsMenusAndInstaller(GameObject go) {
            if (go.transform.childCount > 0) return false;
            foreach (var c in go.GetComponents<Component>()) {
                if (c is Transform) continue;
                var t = c.GetType();
                if (t == PackageBinding.SpsNdmfSpsMenusType) continue;
                if (t == PackageBinding.MaMenuInstallerType) continue;
                return false;
            }
            return true;
        }

        private static List<Component> FindSpsOptionsContainers(GameObject root) {
            var result = new List<Component>();
            foreach (var c in root.GetComponentsInChildren(PackageBinding.VrcfVrcFuryType, true)) {
                var content = GetField(c, "content");
                if (content != null && content.GetType() == PackageBinding.VrcfSpsOptionsType) {
                    result.Add(c);
                }
            }
            return result;
        }

        private static object GetField(object obj, string name) {
            if (obj == null) return null;
            for (var t = obj.GetType(); t != null && t != typeof(object); t = t.BaseType) {
                var f = t.GetField(name, FieldFlags | BindingFlags.DeclaredOnly);
                if (f != null) return f.GetValue(obj);
            }
            return null;
        }

        private static void SetField(object obj, string name, object value) {
            for (var t = obj.GetType(); t != null && t != typeof(object); t = t.BaseType) {
                var f = t.GetField(name, FieldFlags | BindingFlags.DeclaredOnly);
                if (f != null) { f.SetValue(obj, value); return; }
            }
        }
    }
}
