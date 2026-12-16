using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatQuarium.Environment.World
{
    /// Switches the water shader to its flat fallback when the active pipeline asset has no camera depth or opaque
    /// texture (the Mobile quality level), so the depth fade and refraction never read an unbound texture.
    public static class WaterQuality
    {
        private const string SimpleKeyword = "_CQ_WATER_SIMPLE";

        /// Re-evaluates the keyword. Called once at start-up; call it again after changing the quality level.
        public static void Apply()
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool full = urp != null && urp.supportsCameraDepthTexture && urp.supportsCameraOpaqueTexture;
            if (full)
            {
                Shader.DisableKeyword(SimpleKeyword);
            }
            else
            {
                Shader.EnableKeyword(SimpleKeyword);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            Apply();
        }
    }
}
