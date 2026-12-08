using System.Collections.Generic;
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
        [SerializeField] private float flatRadius = 78f;
        [SerializeField] private float groundLevel = 22f;
        [SerializeField] private float blendWidth = 36f;

        [Header("Path (from the town to the lake)")]
        [SerializeField] private Vector2[] pathPoints =
        {
            new Vector2(445f, 239f), new Vector2(425f, 239f), new Vector2(405f, 238f),
            new Vector2(340f, 228f), new Vector2(265f, 295f), new Vector2(240f, 262f)
        };
        [SerializeField] private float pathWidth = 4f;
        [Tooltip("Path point where the reserve entrance gate stands.")]
        [SerializeField] private int gatePointIndex = 2;

        [Header("Player start")]
        [SerializeField] private Vector2 spawnOffset = new Vector2(-12f, 9f);
        [SerializeField] private float spawnYaw;

        [Header("Streets")]
        [SerializeField] private TownStreet[] streets =
        {
            // Main Street first: it passes the shop and leads out to the reserve.
            new TownStreet(new Vector2(-55f, 9f), new Vector2(55f, 9f), 8f),
            new TownStreet(new Vector2(-55f, -33f), new Vector2(55f, -33f), 7f),
            new TownStreet(new Vector2(-55f, 42f), new Vector2(55f, 42f), 7f),
            new TownStreet(new Vector2(-34f, -52f), new Vector2(-34f, 52f), 7f),
            new TownStreet(new Vector2(7f, -52f), new Vector2(7f, 52f), 7f),
            new TownStreet(new Vector2(45f, -52f), new Vector2(45f, 52f), 7f)
        };
        [SerializeField] private float pavementWidth = 3f;

        [Header("Park (relative to the centre)")]
        [SerializeField] private Rect park = new Rect(-27.5f, -26.5f, 28f, 28.5f);

        [Header("Shop expansions")]
        [Tooltip("Width of the wing to the left of the shop, seen from above with its front away from you.")]
        [SerializeField] private float leftWingWidth = 6f;
        [Tooltip("Width of each of the two wings to its right.")]
        [SerializeField] private float rightWingWidth = 4.5f;

        [Header("Buildings")]
        [Tooltip("How far a building's front may stand back from the pavement it faces.")]
        [SerializeField] private float maxSetback = 3f;
        [SerializeField] private TownBuilding[] buildings =
        {
            new TownBuilding("Fish Shop", TownBuildingKind.Shop, TownFacing.South, new Vector2(-12f, 24f),
                new Vector3(12f, 4.5f, 14f), new Color(0.35f, 0.65f, 0.75f), true, 4f),
            new TownBuilding("Hardware", TownBuildingKind.Shop, TownFacing.South, new Vector2(-48f, 23f),
                new Vector3(10f, 7f, 12f), new Color(0.65f, 0.34f, 0.27f)),
            new TownBuilding("Pawn Shop", TownBuildingKind.Shop, TownFacing.South, new Vector2(19f, 22f),
                new Vector3(9f, 7.5f, 10f), new Color(0.75f, 0.6f, 0.3f)),
            new TownBuilding("Cafe", TownBuildingKind.Shop, TownFacing.South, new Vector2(28.5f, 22f),
                new Vector3(8f, 10f, 10f), new Color(0.6f, 0.7f, 0.5f)),
            new TownBuilding("Books", TownBuildingKind.Shop, TownFacing.South, new Vector2(35.5f, 22f),
                new Vector3(5f, 7f, 10f), new Color(0.55f, 0.6f, 0.68f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.West, new Vector2(56f, 21f),
                new Vector3(8f, 3.5f, 7f), new Color(0.85f, 0.8f, 0.7f)),
            new TownBuilding("Toys", TownBuildingKind.Shop, TownFacing.North, new Vector2(19.5f, -4f),
                new Vector3(10f, 10f, 10f), new Color(0.8f, 0.5f, 0.45f)),
            new TownBuilding("Florist", TownBuildingKind.Shop, TownFacing.North, new Vector2(32f, -4f),
                new Vector3(11f, 7f, 10f), new Color(0.7f, 0.65f, 0.8f)),
            new TownBuilding("", TownBuildingKind.Apartments, TownFacing.North, new Vector2(-48f, -4f),
                new Vector3(11f, 12f, 10f), new Color(0.76f, 0.68f, 0.52f)),
            new TownBuilding("", TownBuildingKind.Apartments, TownFacing.East, new Vector2(-46.5f, -19f),
                new Vector3(11f, 9f, 10f), new Color(0.65f, 0.34f, 0.27f)),
            new TownBuilding("", TownBuildingKind.Apartments, TownFacing.South, new Vector2(20f, -20.5f),
                new Vector3(11f, 12f, 10f), new Color(0.85f, 0.8f, 0.7f)),
            new TownBuilding("", TownBuildingKind.Apartments, TownFacing.South, new Vector2(32.5f, -20.5f),
                new Vector3(11f, 9f, 10f), new Color(0.55f, 0.6f, 0.68f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.West, new Vector2(56f, -6f),
                new Vector3(8f, 3.5f, 7f), new Color(0.9f, 0.75f, 0.55f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.West, new Vector2(56f, -18f),
                new Vector3(8f, 3.5f, 7f), new Color(0.6f, 0.7f, 0.5f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(-48f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.85f, 0.8f, 0.7f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(-23f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.8f, 0.5f, 0.45f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(-14f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.6f, 0.7f, 0.5f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(-5f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.7f, 0.65f, 0.8f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(18f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.9f, 0.75f, 0.55f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(26f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.55f, 0.6f, 0.68f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.North, new Vector2(34f, -44.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.76f, 0.68f, 0.52f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.West, new Vector2(56f, -44.5f),
                new Vector3(8f, 3.5f, 7f), new Color(0.65f, 0.34f, 0.27f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(-47f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.7f, 0.65f, 0.8f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(-23f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.9f, 0.75f, 0.55f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(-14f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.55f, 0.6f, 0.68f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(-5f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.76f, 0.68f, 0.52f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(18f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.65f, 0.34f, 0.27f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(26f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.85f, 0.8f, 0.7f)),
            new TownBuilding("", TownBuildingKind.House, TownFacing.South, new Vector2(34f, 53.5f),
                new Vector3(7f, 3.5f, 8f), new Color(0.8f, 0.5f, 0.45f))
        };

        public Vector2 Centre => centre;
        public float FlatRadius => flatRadius;
        public float GroundLevel => groundLevel;
        public float BlendWidth => blendWidth;
        public Vector2[] PathPoints => pathPoints;
        public float PathWidth => pathWidth;
        public int GatePointIndex => gatePointIndex;
        public Vector2 SpawnPosition => centre + spawnOffset;
        public float SpawnYaw => spawnYaw;
        public TownBuilding[] Buildings => buildings;
        public TownStreet[] Streets => streets;
        public float PavementWidth => pavementWidth;
        public Rect Park => park;

        /// The rooms that can be added to an enterable building.
        public ShopPlan PlanFor(TownBuilding shop)
        {
            return new ShopPlan(shop.Size, shop.BackroomDepth, leftWingWidth, rightWingWidth);
        }

        private void OnValidate()
        {
            List<string> problems = new List<string>();
            FindLayoutProblems(problems);
            foreach (string problem in problems)
            {
                Debug.LogError($"{name}: {problem}", this);
            }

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
            // Only the flat part has to fit: the slope down to the wild ground may run off the edge of the terrain.
            bool offTerrain = centre.x - flatRadius < 0f || centre.y - flatRadius < 0f
                || centre.x + flatRadius > terrain.Size || centre.y + flatRadius > terrain.Size;
            float lakeGap = Vector2.Distance(centre, terrain.LakeCentre) - terrain.LakeRadius;
            float riverGap = Mathf.Sqrt(Polyline.SqrDistance(terrain.RiverPoints, centre, out _, out _));
            if (offTerrain || lakeGap < reach || riverGap < reach || centre.y - reach < terrain.CoastZ)
            {
                Debug.LogError($"{name}: the town must be on the terrain and clear of all water.", this);
            }
        }

        /// Adds a message for everything wrong with where the streets, park and buildings are.
        public void FindLayoutProblems(List<string> problems)
        {
            for (int i = 0; i < streets.Length; i++)
            {
                if (!streets[i].IsValid)
                {
                    problems.Add($"street {i} must run east or north from its start, and have a width.");
                }
                else if (!OnFlatGround(streets[i].Area(pavementWidth)))
                {
                    problems.Add($"street {i} reaches past the flat ground.");
                }
            }

            if (!OnFlatGround(park) || OverlapsStreet(park))
            {
                problems.Add("the park must be on flat ground and clear of the streets.");
            }

            for (int i = 0; i < buildings.Length; i++)
            {
                FindBuildingProblems(i, problems);
            }
        }

        private void FindBuildingProblems(int index, List<string> problems)
        {
            TownBuilding building = buildings[index];
            Rect footprint = building.Footprint;
            if (!OnFlatGround(footprint))
            {
                problems.Add($"building {index} reaches past the flat ground.");
            }

            if (building.BackroomDepth < 0f || building.BackroomDepth >= building.Size.z)
            {
                problems.Add($"building {index}'s backroom must be shallower than the building.");
            }

            if (building.Enterable)
            {
                FindExpansionProblems(index, problems);
            }

            if (OverlapsStreet(footprint) || footprint.Overlaps(park))
            {
                problems.Add($"building {index} stands on a street or the park.");
            }

            if (!FacesStreet(building))
            {
                problems.Add($"building {index} does not front a pavement.");
            }

            for (int other = index + 1; other < buildings.Length; other++)
            {
                if (footprint.Overlaps(buildings[other].Footprint))
                {
                    problems.Add($"buildings {index} and {other} overlap.");
                }
            }
        }

        // The ground the shop will take up once it has grown.
        private void FindExpansionProblems(int index, List<string> problems)
        {
            TownBuilding shop = buildings[index];
            ShopPlan plan = PlanFor(shop);
            Rect[] rooms = { plan.LeftWing, plan.RightWing, plan.FarWing, plan.Breeding, plan.BreedingExtension };
            Vector2 right = new Vector2(shop.Facing.y, -shop.Facing.x);
            foreach (Rect room in rooms)
            {
                Vector2 a = shop.Offset + right * room.xMin + shop.Facing * room.yMin;
                Vector2 b = shop.Offset + right * room.xMax + shop.Facing * room.yMax;
                Rect area = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x),
                    Mathf.Max(a.y, b.y));
                bool blocked = !OnFlatGround(area) || OverlapsStreet(area) || area.Overlaps(park);
                for (int other = 0; other < buildings.Length; other++)
                {
                    blocked |= other != index && area.Overlaps(buildings[other].Footprint);
                }

                if (blocked)
                {
                    problems.Add($"building {index} has no space to expand into.");
                    return;
                }
            }
        }

        private bool OnFlatGround(Rect area)
        {
            float farX = Mathf.Max(Mathf.Abs(area.xMin), Mathf.Abs(area.xMax));
            float farZ = Mathf.Max(Mathf.Abs(area.yMin), Mathf.Abs(area.yMax));
            return farX * farX + farZ * farZ <= flatRadius * flatRadius;
        }

        private bool OverlapsStreet(Rect area)
        {
            foreach (TownStreet street in streets)
            {
                if (area.Overlaps(street.Area(pavementWidth))) return true;
            }

            return false;
        }

        private bool FacesStreet(TownBuilding building)
        {
            Vector2 ahead = building.Offset + building.Facing * (building.Size.z * 0.5f + maxSetback);
            foreach (TownStreet street in streets)
            {
                if (street.Area(pavementWidth).Contains(ahead)) return true;
            }

            return false;
        }
    }
}
