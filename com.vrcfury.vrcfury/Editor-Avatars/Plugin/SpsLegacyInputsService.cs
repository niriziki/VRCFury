using VF.Feature.Base;
using VF.Injector;
using VF.Service;

namespace VF.Plugin {
    /**
     * Upstream's SpsAutoUpgradeService converts every DPS / TPS plug and socket on the avatar
     * to SPS before the bake, deleting their lights and contacts along the way. SPS-NDMF only
     * touches what carries an SPS component, so this runs just the part existing SPS plugs and
     * sockets depend on: reading their settings from the legacy setup they were placed on.
     */
    [VFService]
    internal class SpsLegacyInputsService {
        [VFAutowired] private readonly SpsAutoUpgradeService autoUpgrade;

        [FeatureBuilderAction(FeatureOrder.AutoUpgradeSps)]
        public void Apply() => autoUpgrade.Apply(false);
    }
}
