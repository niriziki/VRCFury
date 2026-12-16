using System.Linq;
using UnityEngine;
using VF.Builder;
using VF.Feature.Base;
using VF.Injector;
using VF.Model.Feature;
using VF.Service;
using VF.Utils;
using VRC.SDK3.Avatars.Components;

namespace VF.Plugin {
    /**
     * The SPS bake services ask for ShowInFirstPerson on every bake root through
     * globals.addOtherFeature. It is implemented as a FeatureBuilder, which SpsServiceFilter
     * rejects wholesale, so SPS silently loses a feature it requested for itself. The builders
     * still reach globals.allBuildersInRun with their models, so apply them here instead.
     *
     * Only the shape SPS actually asks for is handled: ShowInFirstPerson always arrives with
     * an object override and onlyIfChildOfHead, which upstream resolves to a head chop entry
     * and nothing else.
     *
     * Whether a bake root is under the head depends on where Modular Avatar moves it, so
     * SpsPostMaHierarchyPass applies ShowInFirstPerson after MA.
     */
    [VFService]
    internal class SpsSelfRequestedFeaturesService {
        [VFAutowired] private readonly GlobalsService globals;
        [VFAutowired] private readonly VRCFArmatureCache armatureCache;
        [VFAutowired] private readonly FakeHeadService fakeHead;

        internal void ApplyShowInFirstPerson() {
#if VRCSDK_HAS_HEAD_CHOP
            var head = armatureCache.FindBoneOnArmatureOrNull(HumanBodyBones.Head);
            if (head == null) return;

            foreach (var model in globals.allBuildersInRun.OfType<FeatureBuilder<ShowInFirstPerson>>().Select(b => b.model)) {
                if (!model.useObjOverride) continue;
                var obj = model.objOverride.asVf();
                if (obj == null) continue;
                if (model.onlyIfChildOfHead && !obj.IsSameOrChildOf(head)) continue;

                var headChopObj = fakeHead.GetHeadChopObj();
                var headChop = headChopObj.GetComponents<VRCHeadChop>()
                    .FirstOrDefault(c => c.targetBones.Length < 32);
                if (headChop == null) headChop = headChopObj.AddComponent<VRCHeadChop>();
                headChop.targetBones = headChop.targetBones.Append(new VRCHeadChop.HeadChopBone() {
                    transform = obj,
                    scaleFactor = 1,
                    applyCondition = VRCHeadChop.HeadChopBone.ApplyCondition.AlwaysApply
                }).ToArray();
            }
#endif
        }
    }
}
