using VF.Feature.Base;
using VF.Injector;
using VF.Service;

namespace VF.Plugin {
    /**
     * TrackingConflictResolverService funnels every tracking control into one layer and has that
     * layer put the tracking state back on a timer. Upstream can afford that because it also
     * takes over the avatar's own tracking controls. Here it only sees the ones SPS made, so
     * the timer would keep reverting whatever the rest of the avatar sets on the same body
     * parts. Without it, the layer only acts when an SPS action starts or stops.
     */
    [VFService]
    internal class SpsTrackingControlRefreshService {
        [VFAutowired] private readonly ControllersService controllers;

        [FeatureBuilderAction(FeatureOrder.TrackingConflictResolver, 1)]
        public void Apply() {
            foreach (var controller in controllers.GetAllUsedControllers()) {
                foreach (var layer in controller.GetLayers()) {
                    if (!layer.name.EndsWith("VRCF Tracking Control Actor")) continue;
                    foreach (var state in layer.allStates) {
                        state.transitions.RemoveAll(t => t.hasExitTime && t.destinationState?.name == "Refresh");
                    }
                }
            }
        }
    }
}
