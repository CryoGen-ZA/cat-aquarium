using CatQuarium.Environment.Day;
using UnityEngine;

namespace CatQuarium.Environment.World
{
    /// Lights the town's street lamps at night. Each machine does its own from the shared clock.
    public class StreetLamps : MonoBehaviour
    {
        [SerializeField] private DayCycle cycle;
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer[] bulbs;
        [SerializeField] private Material lit;
        [SerializeField] private Material unlit;

        private bool _on;

        private void Update()
        {
            // Asked rather than told, so that they also go out on leaving a session, which announces nothing.
            bool night = cycle.isActiveAndEnabled && cycle.Day > 0 && cycle.Phase == DayPhase.Night;
            if (night != _on)
            {
                Switch(night);
            }
        }

        /// Turns every lamp and bulb on or off. The lighting bake also uses this.
        public void Switch(bool on)
        {
            _on = on;
            foreach (Light lamp in lights)
            {
                lamp.enabled = on;
            }

            foreach (Renderer bulb in bulbs)
            {
                bulb.sharedMaterial = on ? lit : unlit;
            }
        }
    }
}
