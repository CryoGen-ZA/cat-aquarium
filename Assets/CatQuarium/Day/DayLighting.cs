using UnityEngine;

namespace CatQuarium.Day
{
    /// Moves the sun and dims the ambient light to match the time of day.
    public class DayLighting : MonoBehaviour
    {
        [SerializeField] private DaySO config;
        [SerializeField] private Light sun;

        private Color _sky;
        private Color _equator;
        private Color _ground;

        private void Awake()
        {
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
        }

        /// Lights the scene for a point in the day, from 0 to 1.
        public void Apply(float progress)
        {
            // The session also ends as the scene closes, when the sun may already be gone.
            if (sun == null) return;

            float yaw = Mathf.Lerp(config.SunriseYaw, config.SunsetYaw, progress);
            sun.transform.rotation = Quaternion.Euler(config.SunPitch.Evaluate(progress), yaw, 0f);
            sun.color = config.SunColour.Evaluate(progress);
            sun.intensity = config.SunIntensity.Evaluate(progress);

            float brightness = config.AmbientBrightness.Evaluate(progress);
            RenderSettings.ambientSkyColor = _sky * brightness;
            RenderSettings.ambientEquatorColor = _equator * brightness;
            RenderSettings.ambientGroundColor = _ground * brightness;
        }
    }
}
