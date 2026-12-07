using UnityEngine;

namespace CatQuarium.World
{
    /// <summary>
    /// Shape of a nature reserve. Distances are in metres, with the ocean on the low-Z side.
    /// </summary>
    [CreateAssetMenu(menuName = "Cat-Quarium/Reserve Terrain", fileName = "ReserveTerrain")]
    public class ReserveTerrainSO : ScriptableObject
    {
        [Header("Terrain")]
        [SerializeField] private float size = 600f;
        [SerializeField] private float height = 60f;
        [SerializeField] private int heightmapResolution = 1025;

        [Header("Coast")]
        [SerializeField] private float seaLevel = 12f;
        [SerializeField] private float coastZ = 100f;
        [SerializeField] private float coastWobble = 14f;
        [SerializeField] private float inlandSlope = 0.05f;
        [SerializeField] private float seabedSlope = 0.12f;
        [SerializeField] private float maxSeaDepth = 10f;

        [Header("Hills")]
        [SerializeField] private float hillHeight = 18f;
        [SerializeField] private float hillScale = 0.012f;
        [SerializeField] private float hillStartDistance = 30f;
        [SerializeField] private int seed = 7;

        [Header("Lake")]
        [SerializeField] private Vector2 lakeCentre = new Vector2(200f, 290f);
        [SerializeField] private float lakeRadius = 45f;
        [SerializeField] private float lakeLevel = 18f;
        [SerializeField] private float lakeDepth = 6f;

        [Header("River (from the lake to the ocean)")]
        [SerializeField] private Vector2[] riverPoints =
        {
            new Vector2(200f, 250f), new Vector2(170f, 215f), new Vector2(205f, 170f),
            new Vector2(185f, 130f), new Vector2(192f, 80f)
        };
        [SerializeField] private float riverWidth = 12f;
        [SerializeField] private float riverDepth = 3f;

        [Header("Banks")]
        [SerializeField] private float bankHeight = 1.2f;
        [SerializeField] private float rimWidth = 3f;
        [SerializeField] private float bankBlendWidth = 25f;

        public float Size => size;
        public float Height => height;
        public int HeightmapResolution => heightmapResolution;
        public float SeaLevel => seaLevel;
        public float CoastZ => coastZ;
        public float CoastWobble => coastWobble;
        public float InlandSlope => inlandSlope;
        public float SeabedSlope => seabedSlope;
        public float MaxSeaDepth => maxSeaDepth;
        public float HillHeight => hillHeight;
        public float HillScale => hillScale;
        public float HillStartDistance => hillStartDistance;
        public int Seed => seed;
        public Vector2 LakeCentre => lakeCentre;
        public float LakeRadius => lakeRadius;
        public float LakeLevel => lakeLevel;
        public float LakeDepth => lakeDepth;
        public Vector2[] RiverPoints => riverPoints;
        public float RiverWidth => riverWidth;
        public float RiverDepth => riverDepth;
        public float BankHeight => bankHeight;
        public float RimWidth => rimWidth;
        public float BankBlendWidth => bankBlendWidth;

        private void OnValidate()
        {
            if (lakeLevel <= seaLevel)
            {
                Debug.LogError($"{name}: the lake must be above sea level or the river runs uphill.", this);
            }

            if (riverPoints == null || riverPoints.Length < 2)
            {
                Debug.LogError($"{name}: the river needs at least two points.", this);
                return;
            }

            if (Vector2.Distance(riverPoints[0], lakeCentre) > lakeRadius)
            {
                Debug.LogError($"{name}: the river must start inside the lake.", this);
            }

            if (riverPoints[riverPoints.Length - 1].y > coastZ - coastWobble)
            {
                Debug.LogError($"{name}: the river must end in the ocean, south of the coast.", this);
            }

            if (lakeLevel + bankHeight >= height || seaLevel - maxSeaDepth < 0f)
            {
                Debug.LogError($"{name}: water levels do not fit inside the terrain height.", this);
            }
        }
    }
}
