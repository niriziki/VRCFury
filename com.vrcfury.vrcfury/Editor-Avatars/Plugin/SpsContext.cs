using System.Collections.Generic;
using UnityEngine;
using VF.Injector;

namespace VF.Plugin {
    /// <summary>
    /// Shared state across NDMF passes during SPS build.
    /// Stored in BuildContext.GetState&lt;SpsContext&gt;().
    /// </summary>
    internal class SpsContext {
        public VRCFuryInjector Injector { get; set; }
        public NdmfAvatarOutput AvatarOutput { get; set; }

        /// <summary>
        /// Animator parameter renames that Modular Avatar will apply to the SPS output, captured
        /// before MA runs because it destroys the components they come from. Passes running after
        /// MA have to look up SPS parameter names through this to reach their final names.
        /// </summary>
        public IReadOnlyDictionary<string, string> ParameterRenames { get; set; }

        /// <summary>
        /// Plug and socket objects with the type name upstream's scale check reports them by,
        /// captured before the build because it destroys the components.
        /// </summary>
        public IReadOnlyList<(GameObject owner, string type)> ScaleCheckedOwners { get; set; } = System.Array.Empty<(GameObject owner, string type)>();

        /// <summary>
        /// Renderers of plugs that SPS deforms, with the bake root they were baked against, the
        /// plug length in the bake root's local space, and the vertex count SPS baked.
        /// </summary>
        public IReadOnlyList<(Renderer renderer, GameObject bakeRoot, float localLength, int vertexCount)> DeformedRenderers { get; set; }
            = System.Array.Empty<(Renderer renderer, GameObject bakeRoot, float localLength, int vertexCount)>();
    }
}
