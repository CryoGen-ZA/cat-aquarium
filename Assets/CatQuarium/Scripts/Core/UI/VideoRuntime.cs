using System.Collections.Generic;
using FishNet.Managing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CatQuarium.Core.UI
{
    /// Owns the scene's local graphics overrides. Never edit the pipeline or volume assets.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class VideoRuntime
    {
        private static readonly int CloudsDisabled = Shader.PropertyToID("_CQ_CloudsDisabled");
        private static readonly int FadeStart = Shader.PropertyToID("_Fade_Start");
        private static readonly int FadeEnd = Shader.PropertyToID("_Fade_End");

        private readonly NetworkManager _network;
        private readonly UniversalAdditionalCameraData _camera;
        private readonly Terrain _terrain = Terrain.activeTerrain;
        private readonly Dictionary<Material, Vector2> _fades = new Dictionary<Material, Vector2>();
        private readonly RenderPipelineAsset _original = QualitySettings.renderPipeline;
        private readonly float _originalCloudsDisabled = Shader.GetGlobalFloat(CloudsDisabled);
        private readonly float _originalBias = QualitySettings.lodBias;
        private readonly int _originalFps = Application.targetFrameRate;
        private readonly int _originalSync = QualitySettings.vSyncCount;
        private readonly UniversalRenderPipelineAsset _pipeline;
        private readonly Volume _volume;
        private readonly float _intensity;
        private readonly ColorAdjustments _colour;
        private readonly ScreenSpaceAmbientOcclusionVolumeOverride _ao;

        // The player camera is created after the menu hands off to FishNet.
        internal static bool Grading { get; private set; }

        /// Whether the shown settings grade the picture, raised on each preview so the player camera can follow.
        internal static event System.Action<bool> GradingPreviewed;

        internal VideoRuntime(NetworkManager network, Camera camera)
        {
            _network = network;
            _camera = camera.GetUniversalAdditionalCameraData();
            _pipeline = Object.Instantiate(UniversalRenderPipeline.asset);
            _pipeline.hideFlags = HideFlags.HideAndDontSave;
            QualitySettings.renderPipeline = _pipeline;

            _volume = new GameObject("Local video settings").AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 1000f;
            VolumeProfile profile = _volume.profile;
            _colour = profile.Add<ColorAdjustments>();
            // The game cameras normally skip post-processing. Do not introduce other effects with the sliders.
            profile.Add<Bloom>().intensity.Override(0f);
            profile.Add<Vignette>().intensity.Override(0f);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.None);
            if (_pipeline.volumeProfile.TryGet(out ScreenSpaceAmbientOcclusionVolumeOverride ao))
            {
                _intensity = ao.intensity;
                _ao = Object.Instantiate(ao);
                profile.components.Add(_ao);
            }

            if (_terrain == null) return;
            foreach (DetailPrototype detail in _terrain.terrainData.detailPrototypes)
            {
                if (detail.prototype == null || !detail.prototype.TryGetComponent(out Renderer renderer)) continue;
                Material material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty(FadeStart) || !material.HasProperty(FadeEnd)) continue;

                _fades[material] = new Vector2(material.GetFloat(FadeStart), material.GetFloat(FadeEnd));
            }
        }

        internal void ShowView(GraphicsPresetsSO.View view)
        {
            if (_terrain == null) return;

            // Editor and player use the same offsets above the terrain, even after sculpting.
            Vector3 eye = view.eye;
            Vector3 target = view.target;
            eye.y += _terrain.SampleHeight(eye) + _terrain.transform.position.y;
            target.y += _terrain.SampleHeight(target) + _terrain.transform.position.y;
            _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        internal void Preview(VideoOptions options)
        {
            Fidelity quality = options.quality;
            _pipeline.renderScale = quality.scale / 100f;
            _pipeline.shadowDistance = quality.shadows;
            _pipeline.mainLightShadowmapResolution = quality.shadowMap;
            _pipeline.shadowCascadeCount = quality.cascades;
            QualitySettings.lodBias = quality.lodBias;
            Shader.SetGlobalFloat(CloudsDisabled, quality.cloudsDisabled ? 1f : 0f);
            if (_ao != null)
            {
                _ao.downsample = quality.occlusion == Occlusion.Half;
                _ao.intensity = quality.occlusion == Occlusion.Off ? 0f : _intensity;
            }

            if (_terrain != null)
            {
                _terrain.detailObjectDistance = quality.details;
                _terrain.treeDistance = quality.trees;
                foreach (var pair in _fades)
                {
                    // Finish shrinking the blades before a whole patch can disappear.
                    float end = Mathf.Min(pair.Value.y, quality.details - 5f);
                    pair.Key.SetFloat(FadeStart, Mathf.Min(pair.Value.x, end * 0.7f));
                    pair.Key.SetFloat(FadeEnd, end);
                }
            }

            PreviewColour(options);
        }

        internal void PreviewColour(VideoOptions options)
        {
            _colour.postExposure.Override(options.brightness / 50f);
            _colour.contrast.Override(options.contrast);
            _camera.renderPostProcessing = options.Grading;
            GradingPreviewed?.Invoke(options.Grading);
        }

        internal void Apply(VideoOptions options)
        {
            Preview(options);
            Grading = options.Grading;
            // FishNet picks the higher of these limits when hosting. Zero leaves the rate to Unity.
            _network.ClientManager.SetFrameRate((ushort)options.fps);
            _network.ServerManager.SetFrameRate((ushort)options.fps);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = options.fps == 0 ? -1 : options.fps;
#if !UNITY_EDITOR
            Vector2Int size = options.resolution;
            if (Screen.width != size.x || Screen.height != size.y)
            {
                Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
            }
#endif
        }

        // The class opts out of automatic cleanup, and the Editor keeps statics between Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            GradingPreviewed = null;
        }

        internal void Dispose()
        {
            foreach (var pair in _fades)
            {
                if (pair.Key == null) continue;
                pair.Key.SetFloat(FadeStart, pair.Value.x);
                pair.Key.SetFloat(FadeEnd, pair.Value.y);
            }

            Grading = false;
            QualitySettings.lodBias = _originalBias;
            Shader.SetGlobalFloat(CloudsDisabled, _originalCloudsDisabled);
            QualitySettings.vSyncCount = _originalSync;
            Application.targetFrameRate = _originalFps;
            if (QualitySettings.renderPipeline == _pipeline)
            {
                QualitySettings.renderPipeline = _original;
            }

            Object.Destroy(_pipeline);
            if (_volume == null) return;
            foreach (VolumeComponent component in _volume.profile.components)
            {
                Object.Destroy(component);
            }

            Object.Destroy(_volume.profile);
            Object.Destroy(_volume.gameObject);
        }
    }
}
