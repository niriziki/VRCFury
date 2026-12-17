using System;
using System.Collections.Generic;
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
     * which covers the copies it makes after Modular Avatar as well. A material that upstream
     * copied earlier in the same build is not where the chain starts, so its patched copy, and
     * the copies upstream puts on other renderers (such as for post-bake actions), are recorded
     * by RegisterCopies against what each renderer slot held before.
     */
    [VFService]
    internal class SpsMaterialOriginService {
        [VFAutowired] private readonly BakeHapticPlugsService bakeHapticPlugsService;
        [VFAutowired] private readonly VFGameObject avatarObject;

        private Dictionary<GameObject, Material[]> materialsBeforePropertyCopies;

        private const string SpsBake = "_SPS_Bake";

        [FeatureBuilderAction(FeatureOrder.HapticsAnimationRewrites, -1)]
        public void Apply() {
            foreach (var rewrite in bakeHapticPlugsService.GetSpsRewrites()) {
                rewrite.configureMaterial = Wrap(rewrite.configureMaterial);
            }
        }

        /**
         * Upstream copies a material whose properties a resting state changes only here, after
         * any material that state swaps in is already in the slot. The copy is a copy of that one.
         */
        [FeatureBuilderAction(FeatureOrder.ApplyModifiedMaterialProperties, -1)]
        public void CaptureBeforePropertyCopies() {
            materialsBeforePropertyCopies = CaptureMaterials(avatarObject);
        }

        internal static Dictionary<GameObject, Material[]> CaptureMaterials(GameObject avatarObject) {
            var materials = new Dictionary<GameObject, Material[]>();
            foreach (var renderer in avatarObject.GetComponentsInChildren<Renderer>(true)) {
                materials[renderer.gameObject] = renderer.sharedMaterials;
            }
            return materials;
        }

        internal void RegisterCopies(IReadOnlyDictionary<GameObject, Material[]> materialsBefore) {
            RegisterCopies(materialsBefore, materialsBeforePropertyCopies);
            RegisterCopies(materialsBeforePropertyCopies, CaptureMaterials(avatarObject));
        }

        private static void RegisterCopies(
            IReadOnlyDictionary<GameObject, Material[]> materialsBefore,
            IReadOnlyDictionary<GameObject, Material[]> materialsAfter) {
            foreach (var pair in materialsAfter) {
                if (!materialsBefore.TryGetValue(pair.Key, out var before)) continue;
                var after = pair.Value;
                for (var slot = 0; slot < Math.Min(before.Length, after.Length); slot++) {
                    if (before[slot] == null || after[slot] == null || after[slot] == before[slot]) continue;
                    // A material that the build swapped in from an asset is not a copy of what it replaced.
                    if (!VrcfObjectFactory.DidCreate(after[slot])) continue;
                    ObjectRegistry.TryRegisterReplacedObject(ObjectRegistry.GetReference(before[slot]), after[slot]);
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
                if (result != null && result != mat && !VrcfObjectFactory.DidCreate(mat)) {
                    ObjectRegistry.TryRegisterReplacedObject(ObjectRegistry.GetReference(mat), result);
                }
                return result;
            };
        }
    }
}
