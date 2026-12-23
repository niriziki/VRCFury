using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Nrzk.SpsMigrator.Copy;
using Nrzk.SpsMigrator.Reflection;

namespace Nrzk.SpsMigrator.Convert {
    internal static class PlugSocketConverter {
        public static void Plan(GameObject root, bool vrcfToSpsNdmf, ConversionPlan plan) {
            var srcPlug = vrcfToSpsNdmf ? PackageBinding.VrcfPlugType : PackageBinding.SpsNdmfPlugType;
            var dstPlug = vrcfToSpsNdmf ? PackageBinding.SpsNdmfPlugType : PackageBinding.VrcfPlugType;
            var srcSock = vrcfToSpsNdmf ? PackageBinding.VrcfSocketType : PackageBinding.SpsNdmfSocketType;
            var dstSock = vrcfToSpsNdmf ? PackageBinding.SpsNdmfSocketType : PackageBinding.VrcfSocketType;

            if (srcPlug == null || dstPlug == null || srcSock == null || dstSock == null) return;

            PlanOne(root, srcPlug, dstPlug, plan);
            PlanOne(root, srcSock, dstSock, plan);
        }

        private static void PlanOne(GameObject root, Type srcType, Type dstType, ConversionPlan plan) {
            foreach (var src in root.GetComponentsInChildren(srcType, true)) {
                var go = src.gameObject;
                var entry = new ConversionEntry {
                    Target = go,
                    SourceTypeName = srcType.FullName,
                    TargetDescription = dstType.FullName,
                };

                if (go.GetComponent(dstType) != null) {
                    entry.Outcome = ConversionOutcome.Skipped;
                    entry.Reason = $"{dstType.Name} already exists on this GameObject";
                } else {
                    entry.Outcome = ConversionOutcome.Converted;
                }
                plan.Entries.Add(entry);
            }
        }

        public static void Execute(GameObject root, bool vrcfToSpsNdmf, ConversionPlan plan, IConversionOps ops) {
            var srcPlug = vrcfToSpsNdmf ? PackageBinding.VrcfPlugType : PackageBinding.SpsNdmfPlugType;
            var dstPlug = vrcfToSpsNdmf ? PackageBinding.SpsNdmfPlugType : PackageBinding.VrcfPlugType;
            var srcSock = vrcfToSpsNdmf ? PackageBinding.VrcfSocketType : PackageBinding.SpsNdmfSocketType;
            var dstSock = vrcfToSpsNdmf ? PackageBinding.SpsNdmfSocketType : PackageBinding.VrcfSocketType;

            if (srcPlug == null || dstPlug == null || srcSock == null || dstSock == null) return;

            // Every counterpart is created before any field is copied, so a reference from one converted
            // component to another (SpsOnAction.target) resolves regardless of conversion order.
            var pending = new List<(Component src, Component dst, ConversionEntry entry)>();
            Create(root, srcPlug, dstPlug, plan, ops, pending);
            Create(root, srcSock, dstSock, plan, ops, pending);
            var ctx = new CopyContext();
            foreach (var (s, d, _) in pending) ctx.Counterparts[s] = d;
            foreach (var (src, dst, entry) in pending) {
                ctx.Warnings.Clear();
                StructuralFieldCopier.CopyFields(src, dst, ctx, src.gameObject.name);
                entry.Warnings.AddRange(ctx.Warnings);
            }
            foreach (var (src, _, _) in pending) ops.Destroy(src);
        }

        private static void Create(GameObject root, Type srcType, Type dstType, ConversionPlan plan, IConversionOps ops,
            List<(Component, Component, ConversionEntry)> pending) {
            foreach (var src in root.GetComponentsInChildren(srcType, true)) {
                var go = src.gameObject;
                var entry = plan.Entries.Find(e => e.Target == go && e.SourceTypeName == srcType.FullName);
                if (entry == null) continue;
                if (entry.Outcome == ConversionOutcome.Skipped) continue;
                var dst = ops.AddComponent(go, dstType);
                ClearResetFlagsMissingFrom(dst, srcType);
                pending.Add((src, dst, entry));
            }
        }

        private static readonly Dictionary<Type, FieldInfo[]> resetFlags = new Dictionary<Type, FieldInfo[]>();

        /**
         * Unity calls Reset() on a component that was just added, and upstream's Reset() marks the data as already
         * upgraded. A source that predates such a mark carries old-format data, so the mark is cleared and the
         * destination's own Upgrade() converts it. Which fields Reset() turns on is learned by calling it.
         */
        internal static void ClearResetFlagsMissingFrom(Component destination, Type sourceType) {
            var dstType = destination.GetType();
            if (!resetFlags.TryGetValue(dstType, out var flags)) {
                flags = FindResetFlags(dstType);
                resetFlags[dstType] = flags;
            }
            foreach (var f in flags) {
                var s = StructuralFieldCopier.FindField(sourceType, f.Name);
                if (s != null && StructuralFieldCopier.ShouldCopy(s)) continue;
                f.SetValue(destination, false);
                EditorUtility.SetDirty(destination);
            }
        }

        private static FieldInfo[] FindResetFlags(Type type) {
            var probe = new GameObject("SpsMigratorResetProbe") { hideFlags = HideFlags.HideAndDontSave };
            try {
                var component = probe.AddComponent(type);
                var bools = new List<FieldInfo>();
                for (var t = type; t != null && t != typeof(object); t = t.BaseType) {
                    foreach (var f in t.GetFields(FieldFlags | BindingFlags.DeclaredOnly)) {
                        if (f.FieldType == typeof(bool) && StructuralFieldCopier.ShouldCopy(f)) bools.Add(f);
                    }
                }
                foreach (var f in bools) f.SetValue(component, false);
                for (var t = type; t != null; t = t.BaseType) {
                    t.GetMethod("Reset", FieldFlags | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null)?.Invoke(component, null);
                }
                return bools.Where(f => (bool)f.GetValue(component)).ToArray();
            } finally {
                UnityEngine.Object.DestroyImmediate(probe);
            }
        }

        private const BindingFlags FieldFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    }
}
