using System;
using System.Collections.Immutable;
using VF.Feature.Base;
using VF.Service;

namespace VF.Plugin {
    /// <summary>
    /// Allowlist of types whose FeatureBuilderActions may run in NDMF mode.
    /// Types not listed here are skipped to ensure SPS processing does not
    /// modify anything unrelated to SPS on the avatar.
    ///
    /// NdmfAvatarOutput isolation (no Descriptor fallback) ensures these
    /// services operate on fresh controllers/menu/params. This allowlist
    /// additionally prevents non-SPS hierarchy and Descriptor changes.
    /// </summary>
    internal static class SpsServiceFilter {
        private static readonly ImmutableHashSet<Type> AllowedTypes = ImmutableHashSet.Create<Type>(
            // ---- SPS core ----
            typeof(SpsLegacyInputsService),
            typeof(BakeHapticPlugsService),
            typeof(BakeHapticSocketsService),
            typeof(BakeHapticVersionsService),
            typeof(OverlappingContactsFixService),
            // ChangeSpsChannelsService: finalizes the contacts of every baked plug and socket,
            // whether or not anything asked for a channel change.
            typeof(ChangeSpsChannelsService),
            // ObjectTreeService: fills in the disabled state of the per-object calculation trees
            // the bake services build.
            typeof(ObjectTreeService),

            // ---- SPS infrastructure ----
            // CleanTmpDirService: upstream moved this from a constructor to a
            // FeatureBuilderAction, so it must be allowed to keep cleaning the temp package.
            typeof(CleanTmpDirService),
            // ObjectCacheService: upstream moved the object path / armature capture out of
            // ApplyFuryConfigs into a FeatureBuilderAction, so it must be allowed to keep running.
            typeof(ObjectCacheService),
            typeof(IsObjectEnabledService),
            typeof(NdmfAnimatorSafetyService),
            typeof(RestingStateService),
            typeof(AvatarBindingStateService),
            typeof(SaveAssetsService),
            typeof(NoBadControllerParamsService),
            typeof(FixPartiallyWeightedAapsService),
            typeof(DisableSyncForAapsService),
            typeof(SpsDeclareExternalAapsService),
            typeof(SpsPlugEnabledParameterService),
            typeof(SpsExternalObjectTogglesService),
            typeof(SpsSelfRequestedFeaturesService),
            typeof(SpsMaterialOriginService),
            typeof(SpsPhysBoneBlockerService),

            // ---- SPS menu ----
            typeof(SpsOptionsService),
            typeof(MenuChangesService),
            typeof(SpsMenuItemsService),

            // ---- Controller/menu/params finalization ----
            // Safe: these operate through ControllersService/MenuService/ExpressionParamsService,
            // which are isolated by NdmfAvatarOutput (SPS-generated data only).
            typeof(FixWriteDefaultsService),
            typeof(CleanupEmptyLayersService),
            typeof(FixMasksService),
            typeof(FixEmptyMotionService),
            typeof(LayerToTreeService),
            typeof(TreeFlatteningService),
            typeof(FixTreeLengthService),
            typeof(MakeControllerNamesUniqueService),
            typeof(MakeAllSyncedDriversLocalService),
            typeof(RemoveVrcGlobalsFromExpressionParamsService),
            typeof(TrackingConflictResolverService),
            typeof(SpsTrackingControlRefreshService),
            typeof(FloatToDriverService),
            typeof(AnimatorLayerControlOffsetService),
            typeof(SpsLayerControlLocalizeService),
            typeof(FinalizeMenuService),
            typeof(FixMenuIconTexturesService),

            // ---- Validation (read-only, no side effects) ----
            typeof(FinalValidationService)
        );

        public static bool IsAllowed(object service) {
            if (service is FeatureBuilder) return false;
            return AllowedTypes.Contains(service.GetType());
        }
    }
}
