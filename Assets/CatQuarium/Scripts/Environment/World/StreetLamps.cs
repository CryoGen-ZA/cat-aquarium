using CatQuarium.Environment.Day;
using UnityEngine;

namespace CatQuarium.Environment.World
{
    /// Switches outdoor lighting at night. Each machine follows the shared clock.
    public class StreetLamps : MonoBehaviour
    {
        [SerializeField] private DayCycle cycle;
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer[] bulbs;
        [SerializeField] private Material lit;
        [SerializeField] private Material unlit;
        [Tooltip("Lighting effects which run only at night.")]
        [SerializeField] private GameObject[] nightEffects = System.Array.Empty<GameObject>();

        private static readonly int NightWindows = Shader.PropertyToID("_CatQuariumNightWindows");
        private bool _on;

        private void OnEnable()
        {
            Shader.SetGlobalFloat(NightWindows, _on ? 1f : 0f);
        }

        private void OnDisable()
        {
            // Shader globals outlive the scene, including when returning to the menu.
            Shader.SetGlobalFloat(NightWindows, 0f);
        }

        private void Update()
        {
            // Asked rather than told, so that they also go out on leaving a session, which announces nothing.
            bool night = cycle.isActiveAndEnabled && cycle.Day > 0 && cycle.Phase == DayPhase.Night;
            if (night != _on)
            {
                Switch(night);
            }
        }

        /// Switches lamps, opaque window glow and night effects together. The lighting bake also uses this.
        public void Switch(bool on)
        {
            _on = on;
            Shader.SetGlobalFloat(NightWindows, on ? 1f : 0f);
            foreach (Light lamp in lights)
            {
                lamp.enabled = on;
            }

            foreach (Renderer bulb in bulbs)
            {
                bulb.sharedMaterial = on ? lit : unlit;
            }

            foreach (GameObject effect in nightEffects)
            {
                effect.SetActive(on);
            }
        }
    }
}
