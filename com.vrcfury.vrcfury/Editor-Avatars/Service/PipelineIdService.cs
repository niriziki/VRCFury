using static VF.Localization.VFLocale;
using JetBrains.Annotations;
using VF.Exceptions;
using VF.Hooks;
using VF.Injector;
using VF.Utils;
using VRC.Core;

namespace VF.Service {
    [VFService]
    internal class PipelineIdService {
        private readonly VFGameObject avatarObject;

        public PipelineIdService(VFGameObject avatarObject) {
            this.avatarObject = avatarObject;
        }

        [CanBeNull]
        public string Get() {
            var id = avatarObject.GetComponent<PipelineManager>().NullSafe()?.blueprintId;
            if (!string.IsNullOrWhiteSpace(id)) return id;
            return null; // SPS-NDMF: whether an avatar without a Blueprint ID can be published is not for SPS to decide
            #pragma warning disable CS0162
            if (IsActuallyUploadingHook.IsPublishing()) {
                throw new VRCFBuilderException(
                    Tr("pipelineIdService.cannotPublishBecauseIts", avatarObject.name)
                );
            }
            return null;
        }
    }
}
