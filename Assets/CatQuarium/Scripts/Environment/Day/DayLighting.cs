using CatQuarium.Environment.Sky;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// Moves the sun and the moon, and sets the sky and ambient light to match the time of day.
    /// </summary>
    /// <remarks>
    /// Only one of sun and moon is on at a time: only the scene's main light casts shadows, and a moon without them
    /// would shine through the roofs.
    /// </remarks>
    public class DayLighting : MonoBehaviour
    {
        // Heights of the sun, in degrees, below which it starts to fade.
        private const float SunFadesBelow = 6f;
        // Heights of the sun between which the water's reflections fade from full to night strength.
        private const float ReflectionsFullAt = 12f;
        private const float ReflectionsLeastAt = -12f;
        // The share of its climb after which the moon is at full strength.
        private const float MoonFullAt = 0.3f;
        private const float MoonDistance = 700f;
        // The water would glow after dark at full strength.
        private const float NightReflections = 0.15f;
        private static readonly int AmbientTime = Shader.PropertyToID("_CQAmbientTime");

        [SerializeField] private DaySO config;
        [SerializeField] private SkySO sky;
        [SerializeField] private Light sun;
        [SerializeField] private Light moon;
        [Tooltip("The moon seen in the sky.")]
        [SerializeField] private Renderer moonBody;

        private Color _sky;
        private Color _equator;
        private Color _ground;
        private SkyRenderer _skyRenderer;
        private bool _knowsAmbient;

        /// How the clouds are drawn. Starts as the sky config's style.
        public CloudStyle CloudStyle
        {
            get => _skyRenderer.CloudStyle;
            set => _skyRenderer.CloudStyle = value;
        }

        /// How much of the sun's strength is left at a height above the horizon, from 0 to 1.
        public static float SunFade(float sunPitch)
        {
            return Mathf.Clamp01(sunPitch / SunFadesBelow);
        }

        /// <summary>
        /// How far the moon has climbed, from 0 to 1. It starts as the sun reaches the horizon.
        /// </summary>
        /// <param name="sunPitch">Degrees the sun is above the horizon.</param>
        /// <param name="lowestSunPitch">Where the sun ends the day, below the horizon.</param>
        public static float MoonRise(float sunPitch, float lowestSunPitch)
        {
            return lowestSunPitch < 0f ? Mathf.Clamp01(sunPitch / lowestSunPitch) : 0f;
        }

        private void Awake()
        {
            RememberAmbient();
            // Every cell at once: the day moves slowly enough that there is little to blend each frame.
            ProbeReferenceVolume.instance.numberOfCellsBlendedPerFrame = int.MaxValue;

            _skyRenderer = new SkyRenderer(sky, RenderSettings.skybox);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(AmbientTime, Vector4.zero);
            _skyRenderer.Dispose();
        }

        private void LateUpdate()
        {
            if (!moonBody.enabled) return;

            Camera view = Camera.main;
            if (view == null) return;

            // Carried along with the viewer, so it never gets any nearer.
            moonBody.transform.position = view.transform.position - moon.transform.forward * MoonDistance;
        }

        /// Lights the scene for a point in the day, from 0 to 1.
        public void Apply(float progress)
        {
            // The session also ends as the scene closes, when the lights may already be gone.
            if (sun == null || moon == null || moonBody == null) return;

            ApplyLights(progress);
            float pitch = config.SunPitch.Evaluate(progress);
            moonBody.enabled = MoonRise(pitch, config.SunPitch.Evaluate(1f)) > 0f;

            // The sun's direction is given even once it is below the horizon, as the sky glows for a while after it.
            Color moonLight = moon.enabled ? moon.color * moon.intensity : Color.black;
            _skyRenderer.Apply(progress, pitch, -sun.transform.forward, -moon.transform.forward, moonLight,
                RenderSettings.ambientSkyColor);
            float daylight = Mathf.InverseLerp(ReflectionsLeastAt, ReflectionsFullAt, pitch);
            Shader.SetGlobalVector(AmbientTime, new Vector4(progress, 1f - daylight, 0f, 0f));
            RenderSettings.reflectionIntensity = Mathf.Lerp(NightReflections, 1f, daylight);

            BlendBounceLight(progress);
        }

        /// Sets the sun, moon and ambient light only, as the lighting bake needs outside Play.
        public void ApplyLights(float progress)
        {
            RememberAmbient();

            float pitch = config.SunPitch.Evaluate(progress);
            float yaw = Mathf.Lerp(config.SunriseYaw, config.SunsetYaw, progress);
            sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            sun.color = config.SunColour.Evaluate(progress);
            sun.intensity = config.SunIntensity.Evaluate(progress) * SunFade(pitch);

            float rise = MoonRise(pitch, config.SunPitch.Evaluate(1f));
            moon.transform.rotation = Quaternion.Euler(rise * config.MoonHeight, config.MoonYaw, 0f);
            moon.color = config.MoonColour;
            moon.intensity = config.MoonIntensity * Mathf.Clamp01(rise / MoonFullAt);

            bool sunIsUp = sun.intensity > 0f;
            sun.enabled = sunIsUp;
            moon.enabled = !sunIsUp;
            RenderSettings.sun = sunIsUp ? sun : moon;

            float brightness = config.AmbientBrightness.Evaluate(progress);
            RenderSettings.ambientSkyColor = _sky * brightness;
            RenderSettings.ambientEquatorColor = _equator * brightness;
            RenderSettings.ambientGroundColor = _ground * brightness;
        }

        private void RememberAmbient()
        {
            if (_knowsAmbient) return;

            _knowsAmbient = true;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
        }

        private static void BlendBounceLight(float progress)
        {
            ProbeReferenceVolume probes = ProbeReferenceVolume.instance;
            // Nothing to blend until the scene's lighting has been baked.
            ProbeVolumeBakingSet baked = probes.currentBakingSet;
            if (baked == null || baked.lightingScenarios.Count < LightingScenarios.All.Length) return;

            (string from, string to, float blend) = LightingScenarios.At(progress);
            if (probes.lightingScenario != from)
            {
                probes.lightingScenario = from;
            }

            probes.BlendLightingScenario(to, blend);
        }
    }
}
