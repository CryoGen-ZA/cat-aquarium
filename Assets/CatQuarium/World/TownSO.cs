using UnityEngine;

namespace CatQuarium.World
{
    /// Layout of the town beside a reserve, and the path between them. Distances are in metres.
    [CreateAssetMenu(menuName = "Cat-Quarium/Town", fileName = "Town")]
    public class TownSO : ScriptableObject
    {
        [SerializeField] private ReserveTerrainSO terrain;

        [Header("Ground")]
        [SerializeField] private Vector2 centre = new Vector2(500f, 230f);
        [SerializeField] private float flatRadius = 45f;
        [SerializeField] private float groundLevel = 22f;
        [SerializeField] private float blendWidth = 35f;
        [SerializeField] private float squareRadius = 15f;

        [Header("Path (from the town to the lake)")]
        [SerializeField] private Vector2[] pathPoints =
        {
            new Vector2(500f, 230f), new Vector2(455f, 230f), new Vector2(405f, 238f),
            new Vector2(340f, 228f), new Vector2(265f, 295f), new Vector2(240f, 262f)
        };
        [SerializeField] private float pathWidth = 4f;
        [Tooltip("Path point where the reserve entrance gate stands.")]
        [SerializeField] private int gatePointIndex = 2;

        [Header("Player start")]
        [SerializeField] private Vector2 spawnOffset = new Vector2(-12f, 10f);
        [SerializeField] private float spawnYaw = 240f;

        [Header("Buildings")]
        [SerializeField] private TownBuilding[] buildings =
        {
            new TownBuilding("Fish Shop", new Vector2(-12f, 24f), new Vector3(12f, 4.5f, 14f),
                new Color(0.35f, 0.65f, 0.75f), true, 4f),
            new TownBuilding("Pawn Shop", new Vector2(12f, 22f), new Vector3(9f, 4.5f, 8f),
                new Color(0.75f, 0.6f, 0.3f)),
            new TownBuilding("", new Vector2(27f, 9f), new Vector3(7f, 3.5f, 7f), new Color(0.85f, 0.8f, 0.7f)),
            new TownBuilding("", new Vector2(27f, -10f), new Vector3(8f, 3.5f, 7f), new Color(0.8f, 0.5f, 0.45f)),
            new TownBuilding("", new Vector2(12f, -23f), new Vector3(7f, 3.5f, 7f), new Color(0.6f, 0.7f, 0.5f)),
            new TownBuilding("", new Vector2(-12f, -23f), new Vector3(8f, 4f, 7f), new Color(0.85f, 0.8f, 0.7f)),
            new TownBuilding("", new Vector2(-28f, -13f), new Vector3(7f, 3.5f, 7f), new Color(0.7f, 0.65f, 0.8f)),
            new TownBuilding("", new Vector2(-29f, 15f), new Vector3(7f, 3.5f, 7f), new Color(0.9f, 0.75f, 0.55f))
        };

        public Vector2 Centre => centre;
        public float FlatRadius => flatRadius;
        public float GroundLevel => groundLevel;
        public float BlendWidth => blendWidth;
        public float SquareRadius => squareRadius;
        public Vector2[] PathPoints => pathPoints;
        public float PathWidth => pathWidth;
        public int GatePointIndex => gatePointIndex;
        public Vector2 SpawnPosition => centre + spawnOffset;
        public float SpawnYaw => spawnYaw;
        public TownBuilding[] Buildings => buildings;

        private void OnValidate()
        {
            ValidateBuildings();

            if (pathPoints.Length < 3 || gatePointIndex < 1 || gatePointIndex > pathPoints.Length - 2)
            {
                Debug.LogError($"{name}: the path needs three or more points, with the gate on an inner one.", this);
            }

            if (terrain == null)
            {
                Debug.LogError($"{name}: assign the terrain this town sits on.", this);
                return;
            }

            if (groundLevel <= terrain.SeaLevel || groundLevel >= terrain.Height)
            {
                Debug.LogError($"{name}: the town ground must be above sea level and inside the terrain.", this);
            }

            float reach = flatRadius + blendWidth;
            bool offTerrain = centre.x - reach < 0f || centre.y - reach < 0f
                || centre.x + reach > terrain.Size || centre.y + reach > terrain.Size;
            float lakeGap = Vector2.Distance(centre, terrain.LakeCentre) - terrain.LakeRadius;
            float riverGap = Mathf.Sqrt(Polyline.SqrDistance(terrain.RiverPoints, centre, out _, out _));
            if (offTerrain || lakeGap < reach || riverGap < reach || centre.y - reach < terrain.CoastZ)
            {
                Debug.LogError($"{name}: the town must be on the terrain and clear of all water.", this);
            }
        }

        private void ValidateBuildings()
        {
            for (int i = 0; i < buildings.Length; i++)
            {
                Rect footprint = buildings[i].Footprint;
                float farX = Mathf.Max(Mathf.Abs(footprint.xMin), Mathf.Abs(footprint.xMax));
                float farZ = Mathf.Max(Mathf.Abs(footprint.yMin), Mathf.Abs(footprint.yMax));
                if (farX * farX + farZ * farZ > flatRadius * flatRadius)
                {
                    Debug.LogError($"{name}: building {i} reaches past the flat ground.", this);
                }

                float backroom = buildings[i].BackroomDepth;
                if (backroom < 0f || backroom >= buildings[i].Size.z)
                {
                    Debug.LogError($"{name}: building {i}'s backroom must be shallower than the building.", this);
                }

                for (int j = i + 1; j < buildings.Length; j++)
                {
                    if (footprint.Overlaps(buildings[j].Footprint))
                    {
                        Debug.LogError($"{name}: buildings {i} and {j} overlap.", this);
                    }
                }
            }
        }
    }
}
