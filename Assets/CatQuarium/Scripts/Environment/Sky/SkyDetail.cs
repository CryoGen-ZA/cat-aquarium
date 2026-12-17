using System;
using UnityEngine;

namespace CatQuarium.Environment.Sky
{
    /// How many samples the sky takes. Fewer is faster and rougher.
    [Serializable]
    public class SkyDetail
    {
        [Tooltip("Steps along each ray through the air.")]
        [SerializeField, Range(2, 16)] private int airSteps;
        [Tooltip("Steps from each of those toward the sun.")]
        [SerializeField, Range(1, 8)] private int airLightSteps;
        [Tooltip("Steps through the cloud layer.")]
        [SerializeField, Range(4, 64)] private int cloudSteps;
        [Tooltip("Steps from each cloud sample toward the light.")]
        [SerializeField, Range(1, 6)] private int cloudLightSteps;

        public SkyDetail(int airSteps, int airLightSteps, int cloudSteps, int cloudLightSteps)
        {
            this.airSteps = airSteps;
            this.airLightSteps = airLightSteps;
            this.cloudSteps = cloudSteps;
            this.cloudLightSteps = cloudLightSteps;
        }

        public int AirSteps => airSteps;
        public int AirLightSteps => airLightSteps;
        public int CloudSteps => cloudSteps;
        public int CloudLightSteps => cloudLightSteps;
    }
}
