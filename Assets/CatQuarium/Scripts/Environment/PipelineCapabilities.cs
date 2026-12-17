using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatQuarium.Environment
{
    /// What the active render pipeline asset provides, for shaders that have a cheaper fallback.
    public static class PipelineCapabilities
    {
        /// Whether the camera depth and opaque textures are on. The Mobile quality level has neither.
        public static bool HasDepthAndOpaqueTextures()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            return urp != null && urp.supportsCameraDepthTexture && urp.supportsCameraOpaqueTexture;
        }
    }
}
