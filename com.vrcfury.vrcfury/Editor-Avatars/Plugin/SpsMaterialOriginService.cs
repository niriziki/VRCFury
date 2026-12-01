using System;
using System.Collections.Generic;
using System.Reflection;
using nadena.dev.ndmf;
using UnityEngine;
using VF.Feature.Base;
using VF.Injector;
using VF.Service;
using VF.Utils;

namespace VF.Plugin {
    /**
     * SPS puts patched copies of the plug's materials on its renderer and into the animations
     * that swap them. Other NDMF plugins find the materials they were configured for through
     * NDMF's ObjectRegistry, so every copy is recorded there as a replacement of the material
     * it was made from. SpsExternalAnimationRewritePass goes through the same configureMaterial,
     * which covers the copies it makes after Modular Avatar as well. Copies that upstream puts on
     * other renderers (such as for post-bake actions) do not go through it, so RegisterCopies
     * reads them from upstream's clone records once the build is done.
     */
    [VFService]
    internal class SpsMaterialOriginService {
        [VFAutowired] private readonly BakeHapticPlugsService bakeHapticPlugsService;

        private const string SpsBake = "_SPS_Bake";

        [FeatureBuilderAction(FeatureOrder.HapticsAnimationRewrites, -1)]
        public void Apply() {
            foreach (var rewrite in bakeHapticPlugsService.GetSpsRewrites()) {
                rewrite.configureMaterial = Wrap(rewrite.configureMaterial);
            }
        }

        private static readonly FieldInfo cloneOriginalsField = typeof(VrcfObjectCloner)
            .GetField("cloneOriginals", BindingFlags.NonPublic | BindingFlags.Static);

        internal static void RegisterCopies(GameObject avatarObject) {
            if (cloneOriginalsField == null) {
                throw new Exception("VrcfObjectCloner.cloneOriginals was not found");
            }
            var cloneOriginals = (Dictionary<UnityEngine.Object, UnityEngine.Object>)cloneOriginalsField.GetValue(null);

            void Register(UnityEngine.Object copy) {
                if (!cloneOriginals.TryGetValue(copy, out var original) || original == null) return;
                Register(original);
                ObjectRegistry.TryRegisterReplacedObject(ObjectRegistry.GetReference(original), copy);
            }

            foreach (var renderer in avatarObject.GetComponentsInChildren<Renderer>(true)) {
                foreach (var mat in renderer.sharedMaterials) {
                    if (mat != null) Register(mat);
                }
            }
        }

        internal static Func<int, Material, Material> Wrap(Func<int, Material, Material> configureMaterial) {
            var bakes = new HashSet<Texture>();
            Texture GetBake(Material mat) {
                return mat != null && mat.HasProperty(SpsBake) ? mat.GetTexture(SpsBake) : null;
            }
            return (slotNum, mat) => {
                // Upstream only recognises the copies it made itself. A copy that another
                // plugin made of one of those is already patched for this plug, which the
                // bake it carries shows, and patching it a second time throws.
                if (bakes.Contains(GetBake(mat))) return mat;

                var result = configureMaterial(slotNum, mat);
                var bake = GetBake(result);
                if (bake != null) bakes.Add(bake);
                if (result != null && result != mat) {
                    ObjectRegistry.TryRegisterReplacedObject(ObjectRegistry.GetReference(mat), result);
                }
                return result;
            };
        }
    }
}
