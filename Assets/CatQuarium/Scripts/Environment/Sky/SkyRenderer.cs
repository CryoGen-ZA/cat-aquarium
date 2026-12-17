using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Environment.Sky
{
    /// <summary>
    /// Drives the scene's sky material: where the sun and moon are, the clouds' drift and style, and the haze, which is
    /// also set as the scene's fog.
    /// </summary>
    /// <remarks>
    /// Works on a copy of the material, so nothing stays changed after Play. Dispose it to put the scene back as it
    /// was.
    /// </remarks>
    public sealed class SkyRenderer : IDisposable
    {
        private const string StylizedKeyword = "_CQ_CLOUDS_STYLIZED";
        // Heights of the sun, in degrees, over which the dusk colours rise to full strength and fade away again.
        private const float TwilightBegins = -14f;
        private const float TwilightPeaks = -2f;
        private const float TwilightFadesFrom = 0f;
        private const float TwilightEnds = 10f;
        // The sky is captured for the water's reflections again once the day has moved this far.
        private const float ReflectionStep = 0.005f;
        private const int LowestReflectionSize = 16;
        // The fine noise drifts faster than the big shapes, so the clouds seem to boil as they move.
        private const float DetailDrift = 1.6f;

        private readonly SkySO _config;
        private readonly Material _original;
        private readonly Material _material;
        private readonly bool _hadFog;
        private readonly FogMode _fogMode;
        private readonly float _fogDensity;
        private readonly Color _fogColour;
        private readonly DefaultReflectionMode _reflectionMode;
        private readonly Texture _reflectionTexture;
        private readonly Camera _camera;
        private readonly RenderTexture _reflection;
        private readonly Vector2 _windDirection;
        private CloudStyle _style;
        private bool _styleApplied;
        private bool _reflectionsInUse;
        private float _reflectedAt = float.NegativeInfinity;

        /// Sets the scene's skybox to a copy of <paramref name="source"/>, which must use the CatQuarium/Sky shader.
        public SkyRenderer(SkySO config, Material source)
        {
            _config = config;
            _original = source;
            _style = config.CloudStyle;
            _material = new Material(source);
            if (!_material.HasProperty(Ids.CloudShape))
            {
                Debug.LogError($"The scene's skybox, {source.name}, does not use the CatQuarium/Sky shader.", source);
            }

            _hadFog = RenderSettings.fog;
            _fogMode = RenderSettings.fogMode;
            _fogDensity = RenderSettings.fogDensity;
            _fogColour = RenderSettings.fogColor;
            _reflectionMode = RenderSettings.defaultReflectionMode;
            _reflectionTexture = RenderSettings.customReflectionTexture;

            // The water reflects whatever Unity treats as the default reflection, which does not follow a changing
            // sky by itself. This camera only photographs the sky; the picture is handed over in CaptureReflections.
            int size = PipelineCapabilities.HasDepthAndOpaqueTextures()
                ? config.ReflectionSize
                : Mathf.Max(LowestReflectionSize, config.ReflectionSize / 2);
            var host = new GameObject("Sky Reflections") { hideFlags = HideFlags.HideAndDontSave };
            _camera = host.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.clearFlags = CameraClearFlags.Skybox;
            _camera.cullingMask = 0;
            _camera.allowHDR = true;

            // Rougher reflections read the smaller mips, so the cubemap needs them.
            _reflection = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf)
            {
                name = "Sky Reflection",
                dimension = TextureDimension.Cube,
                useMipMap = true,
                autoGenerateMips = true,
                hideFlags = HideFlags.HideAndDontSave
            };
            _reflection.Create();

            float heading = config.WindHeading * Mathf.Deg2Rad;
            _windDirection = new Vector2(Mathf.Sin(heading), Mathf.Cos(heading));

            RenderSettings.skybox = _material;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
        }

        /// How the clouds are drawn. Starts as the config's style and can be changed while playing.
        public CloudStyle CloudStyle
        {
            get => _style;
            set
            {
                _style = value;
                _styleApplied = false;
            }
        }

        /// How much dusk or dawn colours the sky, from 0 (full day or night) to 1 (the sun on the horizon).
        public static float Twilight(float sunPitch)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TwilightBegins, TwilightPeaks, sunPitch))
                * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(TwilightFadesFrom, TwilightEnds, sunPitch)));
        }

        /// How far wind has carried a noise texture, as a fraction of one tile, from 0 to 1.
        public static float Scroll(double metres, float tileSize)
        {
            double tiles = metres / tileSize;
            return (float)(tiles - Math.Floor(tiles));
        }

        /// <summary>
        /// Lights the sky for a point in the day.
        /// </summary>
        /// <param name="progress">Where the day is, from 0 to 1.</param>
        /// <param name="sunPitch">Degrees the sun is above the horizon, which may be negative.</param>
        /// <param name="towardSun">Unit direction to the sun, even while it is below the horizon.</param>
        /// <param name="towardMoon">Unit direction to the moon.</param>
        /// <param name="moonLight">The moon's light, black while it is down.</param>
        /// <param name="ambient">The scene's ambient sky colour.</param>
        public void Apply(float progress, float sunPitch, Vector3 towardSun, Vector3 towardMoon, Color moonLight,
            Color ambient)
        {
            SkySO c = _config;
            SkyDetail detail = PipelineCapabilities.HasDepthAndOpaqueTextures() ? c.High : c.Low;
            Color haze = c.HazeColour.Evaluate(progress);

            _material.SetFloat(Ids.RayleighScale, c.RayleighScale);
            _material.SetFloat(Ids.MieScale, c.MieScale);
            _material.SetFloat(Ids.OzoneScale, c.OzoneScale);
            _material.SetFloat(Ids.MieG, c.MieAnisotropy);
            _material.SetFloat(Ids.SunPower, c.SunPower);
            _material.SetFloat(Ids.SunExtinction, c.SunReddening);
            _material.SetFloat(Ids.AtmosphereSteps, detail.AirSteps);
            _material.SetFloat(Ids.AtmosphereLightSteps, detail.AirLightSteps);
            _material.SetFloat(Ids.SunDiscSize, c.SunDiscSize);
            _material.SetFloat(Ids.SunDiscPower, c.SunDiscBrightness);
            _material.SetColor(Ids.NightColour, c.NightSky);

            _material.SetFloat(Ids.CloudBase, c.BaseAltitude);
            _material.SetFloat(Ids.CloudTop, c.TopAltitude);
            _material.SetFloat(Ids.CloudCoverage, c.Coverage);
            _material.SetFloat(Ids.CloudDensity, c.Density);
            _material.SetFloat(Ids.CloudShapeTile, c.ShapeSize);
            _material.SetFloat(Ids.CloudDetailTile, c.DetailSize);
            _material.SetFloat(Ids.CloudDetailAmount, c.DetailErosion);
            _material.SetFloat(Ids.CloudRange, c.Range);
            _material.SetFloat(Ids.CloudSteps, detail.CloudSteps);
            _material.SetFloat(Ids.CloudLightSteps, detail.CloudLightSteps);
            _material.SetFloat(Ids.CloudLightStrength, c.Sunlight);
            _material.SetFloat(Ids.CloudAmbient, c.SkyLight);
            _material.SetFloat(Ids.CloudSilver, c.SilverLining);
            _material.SetFloat(Ids.CloudPowder, c.DarkEdges);
            _material.SetFloat(Ids.StylizedSoftness, c.StylizedSoftness);
            _material.SetFloat(Ids.StylizedDensity, c.StylizedDensity);

            float twilight = Twilight(sunPitch);
            Color hazeLinear = haze.linear;
            Color skyLight = Color.Lerp(ambient.linear, hazeLinear * 0.8f, twilight);
            _material.SetFloat(Ids.Twilight, twilight);
            _material.SetFloat(Ids.TwilightGlow, c.AfterGlow);
            _material.SetVector(Ids.SunDirection, towardSun);
            _material.SetVector(Ids.MoonDirection, towardMoon);
            _material.SetVector(Ids.MoonColour, moonLight.linear * c.Moonlight);
            _material.SetVector(Ids.HazeColour, hazeLinear);
            _material.SetVector(Ids.Ambient, skyLight);
            ApplyWind(c);
            ApplyStyle();

            RenderSettings.fogColor = haze;
            RenderSettings.fogDensity = c.HazeDensity;
            CaptureReflections(progress);
        }

        /// Puts the skybox and fog back as they were.
        public void Dispose()
        {
            RenderSettings.skybox = _original;
            RenderSettings.fog = _hadFog;
            RenderSettings.fogMode = _fogMode;
            RenderSettings.fogDensity = _fogDensity;
            RenderSettings.fogColor = _fogColour;
            RenderSettings.defaultReflectionMode = _reflectionMode;
            RenderSettings.customReflectionTexture = _reflectionTexture;
            if (_camera != null)
            {
                UnityEngine.Object.Destroy(_camera.gameObject);
            }

            UnityEngine.Object.Destroy(_reflection);
            UnityEngine.Object.Destroy(_material);
        }

        private void ApplyWind(SkySO c)
        {
            double travelled = Time.timeAsDouble * c.WindSpeed;
            // The noise is sampled against the wind so the clouds travel with it.
            float shapeX = Scroll(-travelled * _windDirection.x, c.ShapeSize);
            float shapeZ = Scroll(-travelled * _windDirection.y, c.ShapeSize);
            float detailX = Scroll(-travelled * DetailDrift * _windDirection.x, c.DetailSize);
            float detailZ = Scroll(-travelled * DetailDrift * _windDirection.y, c.DetailSize);
            _material.SetVector(Ids.ShapeScroll, new Vector4(shapeX, 0f, shapeZ, 0f));
            _material.SetVector(Ids.DetailScroll, new Vector4(detailX, 0f, detailZ, 0f));
        }

        private void ApplyStyle()
        {
            if (_styleApplied) return;

            _styleApplied = true;
            if (_style == CloudStyle.Stylized)
            {
                _material.EnableKeyword(StylizedKeyword);
            }
            else
            {
                _material.DisableKeyword(StylizedKeyword);
            }

            _reflectedAt = float.NegativeInfinity;
        }

        // Photographs the sky now and then, and makes the picture the scene's default reflection.
        private void CaptureReflections(float progress)
        {
            if (Mathf.Abs(progress - _reflectedAt) < ReflectionStep) return;

            _reflectedAt = progress;
            // The clouds are high enough that the sky hardly changes between places, but follow the player anyway.
            Camera view = Camera.main;
            if (view != null)
            {
                _camera.transform.position = view.transform.position;
            }

            if (!_camera.RenderToCubemap(_reflection) || _reflectionsInUse) return;

            _reflectionsInUse = true;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = _reflection;
        }

        private static class Ids
        {
            internal static readonly int CloudShape = Shader.PropertyToID("_CloudShape");
            internal static readonly int SunDirection = Shader.PropertyToID("_CQ_SunDir");
            internal static readonly int MoonDirection = Shader.PropertyToID("_CQ_MoonDir");
            internal static readonly int MoonColour = Shader.PropertyToID("_CQ_MoonColour");
            internal static readonly int HazeColour = Shader.PropertyToID("_CQ_HazeColour");
            internal static readonly int Ambient = Shader.PropertyToID("_CQ_Ambient");
            internal static readonly int ShapeScroll = Shader.PropertyToID("_CQ_ShapeScroll");
            internal static readonly int DetailScroll = Shader.PropertyToID("_CQ_DetailScroll");
            internal static readonly int RayleighScale = Shader.PropertyToID("_RayleighScale");
            internal static readonly int MieScale = Shader.PropertyToID("_MieScale");
            internal static readonly int OzoneScale = Shader.PropertyToID("_OzoneScale");
            internal static readonly int MieG = Shader.PropertyToID("_MieG");
            internal static readonly int SunPower = Shader.PropertyToID("_SunPower");
            internal static readonly int SunExtinction = Shader.PropertyToID("_SunExtinction");
            internal static readonly int Twilight = Shader.PropertyToID("_CQ_Twilight");
            internal static readonly int TwilightGlow = Shader.PropertyToID("_TwilightGlow");
            internal static readonly int AtmosphereSteps = Shader.PropertyToID("_AtmosphereSteps");
            internal static readonly int AtmosphereLightSteps = Shader.PropertyToID("_AtmosphereLightSteps");
            internal static readonly int NightColour = Shader.PropertyToID("_NightColour");
            internal static readonly int SunDiscSize = Shader.PropertyToID("_SunDiscSize");
            internal static readonly int SunDiscPower = Shader.PropertyToID("_SunDiscPower");
            internal static readonly int CloudBase = Shader.PropertyToID("_CloudBase");
            internal static readonly int CloudTop = Shader.PropertyToID("_CloudTop");
            internal static readonly int CloudCoverage = Shader.PropertyToID("_CloudCoverage");
            internal static readonly int CloudDensity = Shader.PropertyToID("_CloudDensity");
            internal static readonly int CloudShapeTile = Shader.PropertyToID("_CloudShapeTile");
            internal static readonly int CloudDetailTile = Shader.PropertyToID("_CloudDetailTile");
            internal static readonly int CloudDetailAmount = Shader.PropertyToID("_CloudDetailAmount");
            internal static readonly int CloudRange = Shader.PropertyToID("_CloudRange");
            internal static readonly int CloudSteps = Shader.PropertyToID("_CloudSteps");
            internal static readonly int CloudLightSteps = Shader.PropertyToID("_CloudLightSteps");
            internal static readonly int CloudLightStrength = Shader.PropertyToID("_CloudLightStrength");
            internal static readonly int CloudAmbient = Shader.PropertyToID("_CloudAmbient");
            internal static readonly int CloudSilver = Shader.PropertyToID("_CloudSilver");
            internal static readonly int CloudPowder = Shader.PropertyToID("_CloudPowder");
            internal static readonly int StylizedSoftness = Shader.PropertyToID("_StylizedSoftness");
            internal static readonly int StylizedDensity = Shader.PropertyToID("_StylizedDensity");
        }
    }
}
