using UnityEngine;

namespace CatQuarium.Environment.Sky
{
    /// <summary>
    /// How the sky looks: its air, the haze on the horizon and its clouds. Where the sun is comes from the day cycle.
    /// </summary>
    [CreateAssetMenu(menuName = "Cat-Quarium/Sky", fileName = "Sky")]
    public class SkySO : ScriptableObject
    {
        [Header("Air")]
        [SerializeField, Range(0f, 4f)] private float rayleighScale = 1f;
        [Tooltip("Blue scattering. More of it makes a bluer day sky and a redder sunset.")]
        [SerializeField, Range(0f, 4f)] private float mieScale = 1f;
        [Tooltip("Haze around the sun. Ozone keeps the zenith blue at sunset.")]
        [SerializeField, Range(0f, 4f)] private float ozoneScale = 1f;
        [SerializeField, Range(0f, 0.99f)] private float mieAnisotropy = 0.76f;
        [SerializeField, Min(0f)] private float sunPower = 22f;
        [Tooltip("How red the sun and the light it casts on the clouds go as it sinks. 0 stays white.")]
        [SerializeField, Range(0f, 2f)] private float sunReddening = 1f;
        [Tooltip("Glow left on the horizon after sunset, in the haze's colour.")]
        [SerializeField, Range(0f, 4f)] private float afterGlow = 1f;
        [Tooltip("Radius of the sun in the sky, in radians.")]
        [SerializeField, Min(0f)] private float sunDiscSize = 0.014f;
        [SerializeField, Min(0f)] private float sunDiscBrightness = 40f;
        [SerializeField] private Color nightSky = new Color(0.012f, 0.02f, 0.045f);

        [Header("Haze")]
        [Tooltip("The colour of the horizon and the fog over the day, from 0 to 1.")]
        [SerializeField] private Gradient hazeColour = new Gradient();
        [Tooltip("How quickly distance fades into the haze. Exponential squared fog.")]
        [SerializeField, Min(0f)] private float hazeDensity = 0.0012f;

        [Header("Clouds")]
        [SerializeField] private CloudStyle cloudStyle = CloudStyle.Realistic;
        [SerializeField, Range(0f, 1f)] private float coverage = 0.4f;
        [Tooltip("Metres above sea level.")]
        [SerializeField, Min(0f)] private float baseAltitude = 1800f;
        [SerializeField, Min(0f)] private float topAltitude = 3000f;
        [Tooltip("Metres a cloud is seen to; further ones fade into the haze.")]
        [SerializeField, Min(1000f)] private float range = 60000f;
        [SerializeField, Min(0f)] private float windSpeed = 12f;
        [Tooltip("Compass degrees the wind blows toward.")]
        [SerializeField] private float windHeading = 70f;

        [Header("Realistic clouds")]
        [Tooltip("Thickness of the cloud, per metre.")]
        [SerializeField, Min(0f)] private float density = 0.006f;
        [Tooltip("Metres across one tile of the large cloud shapes.")]
        [SerializeField, Min(100f)] private float shapeSize = 9000f;
        [SerializeField, Min(100f)] private float detailSize = 1500f;
        [Tooltip("How much of the edges the fine noise eats away.")]
        [SerializeField, Range(0f, 1f)] private float detailErosion = 0.55f;
        [Tooltip("Bright rim on the side facing the sun.")]
        [SerializeField, Range(0f, 2f)] private float silverLining = 1f;
        [Tooltip("Darkening where a cloud is thin.")]
        [SerializeField, Range(0f, 1f)] private float darkEdges = 0.3f;

        [Header("Stylized clouds")]
        [SerializeField, Min(0f)] private float stylizedDensity = 0.007f;
        [SerializeField, Range(0.005f, 0.3f)] private float stylizedSoftness = 0.1f;

        [Header("Cloud light")]
        [SerializeField, Min(0f)] private float sunlight = 3f;
        [Tooltip("Strength of the sky's own light on the clouds.")]
        [SerializeField, Min(0f)] private float skyLight = 1f;
        [Tooltip("Moonlight on the clouds, on top of the moon's own strength.")]
        [SerializeField, Min(0f)] private float moonlight = 0.6f;

        [Header("Quality")]
        [Tooltip("Used on the Mobile quality level.")]
        [SerializeField] private SkyDetail low = new SkyDetail(4, 2, 12, 2);
        [SerializeField] private SkyDetail high = new SkyDetail(8, 4, 24, 3);
        [Tooltip("Pixels along one side of the sky picture the water reflects, a power of two. Halved on the Mobile "
            + "quality level.")]
        [SerializeField, Min(16)] private int reflectionSize = 128;

        public float RayleighScale => rayleighScale;
        public float MieScale => mieScale;
        public float OzoneScale => ozoneScale;
        public float MieAnisotropy => mieAnisotropy;
        public float SunPower => sunPower;
        public float SunReddening => sunReddening;
        public float AfterGlow => afterGlow;
        public float SunDiscSize => sunDiscSize;
        public float SunDiscBrightness => sunDiscBrightness;
        public Color NightSky => nightSky;
        public Gradient HazeColour => hazeColour;
        public float HazeDensity => hazeDensity;
        public CloudStyle CloudStyle => cloudStyle;
        public float Coverage => coverage;
        public float BaseAltitude => baseAltitude;
        public float TopAltitude => topAltitude;
        public float Range => range;
        public float WindSpeed => windSpeed;
        public float WindHeading => windHeading;
        public float Density => density;
        public float ShapeSize => shapeSize;
        public float DetailSize => detailSize;
        public float DetailErosion => detailErosion;
        public float SilverLining => silverLining;
        public float DarkEdges => darkEdges;
        public float StylizedDensity => stylizedDensity;
        public float StylizedSoftness => stylizedSoftness;
        public float Sunlight => sunlight;
        public float SkyLight => skyLight;
        public float Moonlight => moonlight;
        public SkyDetail Low => low;
        public SkyDetail High => high;
        public int ReflectionSize => reflectionSize;

        private void OnValidate()
        {
            if (topAltitude <= baseAltitude)
            {
                Debug.LogError($"{name}: the clouds' top must be above their base.", this);
            }

            if (!Mathf.IsPowerOfTwo(reflectionSize))
            {
                Debug.LogError($"{name}: the reflection size must be a power of two.", this);
            }

            if (hazeColour.colorKeys.Length == 0)
            {
                Debug.LogError($"{name}: the haze needs at least one colour.", this);
            }
        }
    }
}
