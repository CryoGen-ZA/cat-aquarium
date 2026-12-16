using UnityEngine;
using UnityEngine.Splines;

namespace CatQuarium.Environment.World
{
    /// Authoring data for the flow-map baker: a spline that follows a stretch of moving water, downstream first.
    /// Lives under an EditorOnly object, so it never ships in a build. Use Cat-Quarium > Water > Bake Flow Map to turn
    /// all of them into the flow map, then fine-tune the result with the Flow Map Painter.
    [RequireComponent(typeof(SplineContainer))]
    public class WaterFlowSpline : MonoBehaviour
    {
        [Tooltip("Half the width of the water this spline drives (m).")]
        [SerializeField, Min(0.5f)] private float halfWidth = 8f;

        [Tooltip("Distance over which the flow fades out beside the water (m).")]
        [SerializeField, Min(0.1f)] private float edgeFade = 4f;

        [Tooltip("Derive the speed from the slope of the water surface under the spline (fast chutes, slow pools).")]
        [SerializeField] private bool autoSpeed = true;

        [Tooltip("Flow speed when Auto Speed is off (1 = fastest the shader shows).")]
        [SerializeField, Range(0f, 1f)] private float speed = 0.3f;

        [SerializeField, Range(0f, 1f)] private float minSpeed = 0.22f;
        [SerializeField, Range(0f, 1f)] private float maxSpeed = 1f;

        [Tooltip("Length at the end over which the flow dissipates and spreads out, for a river mouth (m). 0 = none.")]
        [SerializeField, Min(0f)] private float endFade;

        [Tooltip("Scales the foam painted where the water surface drops steeply.")]
        [SerializeField, Range(0f, 2f)] private float foamScale = 1f;

        public float HalfWidth => halfWidth;
        public float EdgeFade => edgeFade;
        public bool AutoSpeed => autoSpeed;
        public float Speed => speed;
        public float MinSpeed => minSpeed;
        public float MaxSpeed => maxSpeed;
        public float EndFade => endFade;
        public float FoamScale => foamScale;

        /// Sets every value; used by tools that create flow splines.
        public void Configure(float halfWidthMeters, float edgeFadeMeters, bool auto, float fixedSpeed, float min, float max, float endFadeMeters,
            float foam)
        {
            halfWidth = Mathf.Max(0.5f, halfWidthMeters);
            edgeFade = Mathf.Max(0.1f, edgeFadeMeters);
            autoSpeed = auto;
            speed = Mathf.Clamp01(fixedSpeed);
            minSpeed = Mathf.Clamp01(min);
            maxSpeed = Mathf.Clamp01(max);
            endFade = Mathf.Max(0f, endFadeMeters);
            foamScale = Mathf.Clamp(foam, 0f, 2f);
        }
    }
}
