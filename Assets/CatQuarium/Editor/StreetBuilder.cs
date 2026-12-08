using System.Collections.Generic;
using System.Linq;
using CatQuarium.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static CatQuarium.Editor.BuilderUtility;
using Random = System.Random;

namespace CatQuarium.Editor
{
    /// <summary>
    /// Lays the streets and fills them and the park. Positions are relative to the town centre, on its flat ground.
    /// Road surfaces have no colliders: walking, riding and the NavMesh use the terrain under them.
    /// </summary>
    internal class StreetBuilder
    {
        /// NavMesh area townsfolk would rather not walk along.
        internal const string RoadArea = "Road";

        private const float SurfaceThickness = 0.02f;
        // Surfaces that overlap sit at slightly different heights, so they do not flicker.
        private const float RoadTop = 0.02f;
        private const float MarkingTop = 0.027f;
        private const float PavementTop = 0.04f;
        private const float Layer = 0.002f;
        private const float CrossingLength = 3f;
        private const float LampSpacing = 16f;
        private const float BenchSpacing = 32f;
        private const float CarSpacing = 6f;
        private const float CarLength = 3.8f;
        private const float CarChance = 0.3f;
        private const int ParkTrees = 12;

        private readonly TownSO _town;
        private readonly List<Light> _lights = new List<Light>();
        private readonly List<Renderer> _bulbs = new List<Renderer>();

        private Material _road;
        private Material _pavement;
        private Material _paint;
        private Material _metal;
        private Material _wood;
        private Material _leaves;
        private Material _stone;
        private Material _water;
        private Material _dark;
        private Material _glass;
        private Material _bulbOff;
        private Material _bulbOn;
        private Material[] _paintwork;
        private Rect _shopFront;

        internal StreetBuilder(TownSO town)
        {
            _town = town;
        }

        internal void Build()
        {
            CreateMaterials();
            _shopFront = ShopFront();
            Transform root = new GameObject("Streets").transform;
            root.position = new Vector3(_town.Centre.x, _town.GroundLevel, _town.Centre.y);

            for (int i = 0; i < _town.Streets.Length; i++)
            {
                CreateSurfaces(root, _town.Streets[i]);
            }

            Random random = new Random(5);
            foreach (TownStreet street in _town.Streets)
            {
                CreateFurniture(root, street);
                ParkCars(root, street, random);
            }

            CreatePark(root, random);
            CreateLampSwitch(root);
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
            {
                // Lamp bulbs change material, which batched geometry cannot.
                if (!_bulbs.Contains(part))
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }
        }

        private void CreateMaterials()
        {
            _road = CreateLitMaterial("Asphalt", new Color(0.17f, 0.17f, 0.19f));
            _pavement = CreateLitMaterial("Pavement", new Color(0.62f, 0.6f, 0.57f));
            _paint = CreateLitMaterial("RoadPaint", new Color(0.92f, 0.91f, 0.84f));
            _metal = CreateLitMaterial("StreetMetal", new Color(0.18f, 0.22f, 0.24f));
            _wood = CreateLitMaterial("Wood", new Color(0.4f, 0.26f, 0.14f));
            _leaves = CreateLitMaterial("Leaves", new Color(0.2f, 0.42f, 0.18f));
            _stone = CreateLitMaterial("Stone", new Color(0.55f, 0.55f, 0.52f));
            _water = CreateLitMaterial("FountainWater", new Color(0.3f, 0.65f, 0.85f));
            _dark = CreateLitMaterial("Tyre", new Color(0.07f, 0.07f, 0.08f));
            _glass = CreateLitMaterial("CarGlass", new Color(0.25f, 0.33f, 0.4f));
            _bulbOff = CreateLitMaterial("BulbOff", new Color(0.75f, 0.74f, 0.68f));
            _bulbOn = CreateMaterial("BulbOn", "Universal Render Pipeline/Unlit", new Color(1f, 0.92f, 0.6f));
            _paintwork = new[]
            {
                CreateLitMaterial("CarRed", new Color(0.65f, 0.1f, 0.1f)),
                CreateLitMaterial("CarBlue", new Color(0.12f, 0.28f, 0.6f)),
                CreateLitMaterial("CarWhite", new Color(0.85f, 0.85f, 0.85f)),
                CreateLitMaterial("CarYellow", new Color(0.9f, 0.7f, 0.15f)),
                CreateLitMaterial("CarGreen", new Color(0.2f, 0.45f, 0.3f))
            };
        }

        // Kept free of cars, trees and benches: the way in, the bicycles and where players start.
        private Rect ShopFront()
        {
            TownBuilding shop = _town.Buildings.First(building => building.Enterable);
            Vector2 middle = shop.Offset + shop.Facing * (shop.Size.z * 0.5f + 8f);
            Vector2 size = shop.Facing.x != 0f ? new Vector2(16f, 24f) : new Vector2(24f, 16f);
            return new Rect(middle - size * 0.5f, size);
        }

        private void CreateSurfaces(Transform root, TownStreet street)
        {
            float lift = street.RunsEastWest ? 0f : Layer;
            float half = street.RoadWidth * 0.5f;
            List<Vector2> junctions = Junctions(street, 0f);
            List<Vector2> crossings = Crossings(street);

            Strip(root, "Road", _road, street, street.From, street.To, 0f, street.RoadWidth, RoadTop + lift);
            for (int side = -1; side <= 1; side += 2)
            {
                float across = side * (half + _town.PavementWidth * 0.5f);
                foreach (Vector2 piece in Without(street.From, street.To, junctions))
                {
                    Strip(root, "Pavement", _pavement, street, piece.x, piece.y, across, _town.PavementWidth,
                        PavementTop + lift);
                }
            }

            foreach (Vector2 piece in Without(street.From, street.To, junctions.Concat(crossings)))
            {
                for (float at = piece.x + 0.75f; at + 1.5f <= piece.y; at += 3f)
                {
                    Strip(root, "CentreLine", _paint, street, at, at + 1.5f, 0f, 0.15f, MarkingTop + lift);
                }
            }

            foreach (Vector2 crossing in crossings)
            {
                for (float across = -half + 0.5f; across <= half - 0.4f; across += 1f)
                {
                    Strip(root, "Crossing", _paint, street, crossing.x + 0.3f, crossing.y - 0.3f, across, 0.5f,
                        MarkingTop + lift);
                }
            }

            foreach (Vector2 piece in Without(street.From, street.To, crossings))
            {
                CreateRoadVolume(root, street, piece);
            }
        }

        // Makes the road costly to walk, except at crossings.
        private static void CreateRoadVolume(Transform root, TownStreet street, Vector2 piece)
        {
            GameObject volumeObject = new GameObject("RoadArea");
            volumeObject.transform.SetParent(root, false);
            volumeObject.transform.localPosition = Point(street, (piece.x + piece.y) * 0.5f, 0f);
            NavMeshModifierVolume volume = volumeObject.AddComponent<NavMeshModifierVolume>();
            float length = piece.y - piece.x;
            volume.center = Vector3.zero;
            volume.size = street.RunsEastWest
                ? new Vector3(length, 1f, street.RoadWidth)
                : new Vector3(street.RoadWidth, 1f, length);
            volume.area = NavMesh.GetAreaFromName(RoadArea);
            if (volume.area < 0)
            {
                Debug.LogError($"Add a NavMesh area called {RoadArea} in Window > AI > Navigation.");
            }
        }

        private static Vector3 Point(TownStreet street, float along, float across, float height = 0f)
        {
            return street.RunsEastWest
                ? new Vector3(along, height, street.Line + across)
                : new Vector3(street.Line + across, height, along);
        }

        private static void Strip(Transform root, string name, Material material, TownStreet street, float from,
            float to, float across, float width, float top)
        {
            float length = to - from;
            Vector3 size = street.RunsEastWest
                ? new Vector3(length, SurfaceThickness, width)
                : new Vector3(width, SurfaceThickness, length);
            CreateBox(name, root, material, Point(street, (from + to) * 0.5f, across, top - SurfaceThickness * 0.5f),
                size);
        }

        // The stretches of a street taken by the roads that cross it, widened by a margin.
        private List<Vector2> Junctions(TownStreet street, float margin)
        {
            List<Vector2> junctions = new List<Vector2>();
            foreach (TownStreet other in _town.Streets)
            {
                if (other.RunsEastWest == street.RunsEastWest) continue;
                if (other.Line < street.From || other.Line > street.To) continue;
                if (street.Line < other.From || street.Line > other.To) continue;

                float half = other.RoadWidth * 0.5f + margin;
                junctions.Add(new Vector2(other.Line - half, other.Line + half));
            }

            return junctions;
        }

        private List<Vector2> Crossings(TownStreet street)
        {
            List<Vector2> crossings = new List<Vector2>();
            foreach (Vector2 junction in Junctions(street, 0f))
            {
                Add(crossings, junction.x - CrossingLength, junction.x);
                Add(crossings, junction.y, junction.y + CrossingLength);
            }

            return crossings;

            void Add(List<Vector2> list, float from, float to)
            {
                if (from >= street.From && to <= street.To)
                {
                    list.Add(new Vector2(from, to));
                }
            }
        }

        // What is left of a stretch once the gaps are taken out.
        private static IEnumerable<Vector2> Without(float from, float to, IEnumerable<Vector2> gaps)
        {
            float at = from;
            foreach (Vector2 gap in gaps.OrderBy(gap => gap.x))
            {
                if (gap.x > at)
                {
                    yield return new Vector2(at, Mathf.Min(gap.x, to));
                }

                at = Mathf.Max(at, gap.y);
            }

            if (at < to)
            {
                yield return new Vector2(at, to);
            }
        }

        private void CreateFurniture(Transform root, TownStreet street)
        {
            float kerb = street.RoadWidth * 0.5f + 0.5f;
            int side = 1;
            for (float at = street.From + 6f; at < street.To; at += LampSpacing)
            {
                if (IsClearOfJunctions(street, at))
                {
                    CreateLamp(root, Point(street, at, side * kerb), Point(street, 0f, -side) - Point(street, 0f, 0f));
                }

                side = -side;
            }

            for (float at = street.From + 14f; at < street.To; at += LampSpacing)
            {
                for (int treeSide = -1; treeSide <= 1; treeSide += 2)
                {
                    float across = treeSide * (kerb + 0.1f);
                    if (IsFree(street, at, across))
                    {
                        CreateTree(root, Point(street, at, across), 1f);
                    }
                }
            }

            side = -1;
            for (float at = street.From + 10f; at < street.To; at += BenchSpacing)
            {
                float across = side * (kerb + 0.2f);
                if (IsFree(street, at, across) && IsFree(street, at + 1.5f, across))
                {
                    // With their backs to the road.
                    Vector3 outwards = Point(street, 0f, side) - Point(street, 0f, 0f);
                    CreateBench(root, Point(street, at, across), outwards);
                    CreateBin(root, Point(street, at + 1.5f, across));
                }

                side = -side;
            }
        }

        // Clear of junctions, crossings and the front of the shop.
        private bool IsFree(TownStreet street, float along, float across)
        {
            Vector3 point = Point(street, along, across);
            return !_shopFront.Contains(new Vector2(point.x, point.z)) && IsClearOfJunctions(street, along);
        }

        private bool IsClearOfJunctions(TownStreet street, float along)
        {
            foreach (Vector2 junction in Junctions(street, CrossingLength + 0.5f))
            {
                if (along > junction.x && along < junction.y) return false;
            }

            return true;
        }

        private void ParkCars(Transform root, TownStreet street, Random random)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float across = side * (street.RoadWidth * 0.5f - 1f);
                for (float at = street.From + 4f; at < street.To - 3f; at += CarSpacing)
                {
                    bool wanted = random.NextDouble() < CarChance;
                    int colour = random.Next(_paintwork.Length);
                    if (!wanted) continue;
                    if (!IsFree(street, at - CarLength * 0.5f, across)) continue;
                    if (!IsFree(street, at + CarLength * 0.5f, across)) continue;

                    CreateCar(root, Point(street, at, across), street.RunsEastWest ? 90f : 0f, _paintwork[colour]);
                }
            }
        }

        private void CreateCar(Transform root, Vector3 position, float yaw, Material paintwork)
        {
            Transform car = CreateGroup("ParkedCar", root, position, Quaternion.Euler(0f, yaw, 0f));
            BoxCollider body = car.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.75f, 0f);
            body.size = new Vector3(1.7f, 1.5f, CarLength);

            CreateBox("Body", car, paintwork, new Vector3(0f, 0.62f, 0f), new Vector3(1.7f, 0.6f, CarLength));
            CreateBox("Windows", car, _glass, new Vector3(0f, 1.14f, -0.2f), new Vector3(1.55f, 0.46f, 1.9f));
            CreateBox("Roof", car, paintwork, new Vector3(0f, 1.41f, -0.2f), new Vector3(1.6f, 0.08f, 1.75f));
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Transform wheel = CreateProp("Wheel", PrimitiveType.Cylinder, car, _dark);
                    wheel.localPosition = new Vector3(x * 0.8f, 0.32f, z * 1.25f);
                    wheel.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.localScale = new Vector3(0.64f, 0.12f, 0.64f);
                }
            }
        }

        // The head reaches out in the given direction, over the road.
        private void CreateLamp(Transform root, Vector3 position, Vector3 towards)
        {
            Transform lamp = CreateGroup("StreetLamp", root, position, Quaternion.LookRotation(towards));
            CreateSolid("Pole", lamp, _metal, new Vector3(0f, 2f, 0f), new Vector3(0.15f, 4f, 0.15f));
            CreateBox("Arm", lamp, _metal, new Vector3(0f, 3.95f, 0.35f), new Vector3(0.1f, 0.1f, 0.8f));
            Transform bulb = CreateBox("Bulb", lamp, _bulbOff, new Vector3(0f, 3.83f, 0.7f),
                new Vector3(0.35f, 0.18f, 0.35f));
            _bulbs.Add(bulb.GetComponent<Renderer>());

            Light light = CreateGroup("Light", lamp, new Vector3(0f, 3.6f, 0.7f), Quaternion.identity)
                .gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.85f, 0.55f);
            light.intensity = 18f;
            light.range = 12f;
            light.enabled = false;
            _lights.Add(light);
        }

        // The cycle is made after the town, and connected to this by the scene builder.
        private void CreateLampSwitch(Transform root)
        {
            StreetLamps lamps = root.gameObject.AddComponent<StreetLamps>();
            SetArray(lamps, "lights", _lights.ToArray());
            SetArray(lamps, "bulbs", _bulbs.ToArray());
            Set(lamps, "lit", _bulbOn);
            Set(lamps, "unlit", _bulbOff);
        }

        private void CreateTree(Transform root, Vector3 position, float scale)
        {
            Transform tree = CreateGroup("Tree", root, position, Quaternion.identity);
            tree.localScale = Vector3.one * scale;
            CapsuleCollider trunkCollider = tree.gameObject.AddComponent<CapsuleCollider>();
            trunkCollider.center = new Vector3(0f, 1.2f, 0f);
            trunkCollider.radius = 0.18f;
            trunkCollider.height = 2.4f;

            Transform trunk = CreateProp("Trunk", PrimitiveType.Cylinder, tree, _wood);
            trunk.localPosition = new Vector3(0f, 1.2f, 0f);
            trunk.localScale = new Vector3(0.3f, 1.2f, 0.3f);
            Transform crown = CreateProp("Crown", PrimitiveType.Sphere, tree, _leaves);
            crown.localPosition = new Vector3(0f, 3.1f, 0f);
            crown.localScale = new Vector3(2.2f, 2f, 2.2f);
        }

        // Sat on facing the given direction.
        private void CreateBench(Transform root, Vector3 position, Vector3 facing)
        {
            Transform bench = CreateGroup("Bench", root, position, Quaternion.LookRotation(facing));
            BoxCollider body = bench.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.45f, 0f);
            body.size = new Vector3(1.8f, 0.9f, 0.55f);
            CreateBox("Seat", bench, _wood, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.08f, 0.5f));
            CreateBox("Back", bench, _wood, new Vector3(0f, 0.75f, -0.23f), new Vector3(1.8f, 0.35f, 0.07f));
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox("Leg", bench, _metal, new Vector3(side * 0.75f, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.45f));
            }
        }

        private void CreateBin(Transform root, Vector3 position)
        {
            Transform bin = CreateGroup("Bin", root, position, Quaternion.identity);
            CreateSolid("Body", bin, _metal, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.9f, 0.45f));
            CreateBox("Lid", bin, _dark, new Vector3(0f, 0.93f, 0f), new Vector3(0.52f, 0.08f, 0.52f));
        }

        private void CreatePark(Transform root, Random random)
        {
            Rect park = _town.Park;
            Transform parent = CreateGroup("Park", root, new Vector3(park.center.x, 0f, park.center.y),
                Quaternion.identity);
            Vector2 half = park.size * 0.5f;

            CreateBox("Square", parent, _pavement, new Vector3(0f, PavementTop - 0.01f, 0f),
                new Vector3(11f, SurfaceThickness, 11f));
            CreateBox("Path", parent, _pavement, new Vector3(0f, PavementTop - 0.01f - Layer, 0f),
                new Vector3(park.width, SurfaceThickness, 2.5f));
            CreateBox("Path", parent, _pavement, new Vector3(0f, PavementTop - 0.01f - Layer * 2f, 0f),
                new Vector3(2.5f, SurfaceThickness, park.height));
            CreateFountain(parent);

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    Vector3 corner = new Vector3(x * 4.2f, 0f, z * 4.2f);
                    CreateBench(parent, corner, -corner);
                    CreateHedges(parent, half, x, z);
                }
            }

            PlantTrees(parent, half, random);
        }

        // Two runs to each corner, stopping short of where the paths leave the park.
        private void CreateHedges(Transform park, Vector2 half, int x, int z)
        {
            const float gap = 2f;
            const float inset = 0.4f;
            CreateSolid("Hedge", park, _leaves,
                new Vector3(x * (half.x + gap) * 0.5f, 0.35f, z * (half.y - inset)),
                new Vector3(half.x - gap, 0.7f, 0.5f));
            CreateSolid("Hedge", park, _leaves,
                new Vector3(x * (half.x - inset), 0.35f, z * (half.y + gap) * 0.5f),
                new Vector3(0.5f, 0.7f, half.y - gap));
        }

        private void CreateFountain(Transform park)
        {
            Transform fountain = CreateGroup("Fountain", park, Vector3.zero, Quaternion.identity);
            Transform basin = CreateProp("Basin", PrimitiveType.Cylinder, fountain, _stone);
            basin.localPosition = new Vector3(0f, 0.3f, 0f);
            basin.localScale = new Vector3(4.4f, 0.3f, 4.4f);
            basin.gameObject.AddComponent<MeshCollider>().convex = true;
            CreateDisc(fountain, _water, 0.61f, 3.9f, 0.02f);
            CreateDisc(fountain, _stone, 1.1f, 0.5f, 0.5f);
            CreateDisc(fountain, _stone, 1.65f, 1.6f, 0.08f);
            CreateDisc(fountain, _water, 1.74f, 1.35f, 0.02f);
        }

        private static void CreateDisc(Transform parent, Material material, float height, float width,
            float halfThickness)
        {
            Transform disc = CreateProp("Disc", PrimitiveType.Cylinder, parent, material);
            disc.localPosition = new Vector3(0f, height, 0f);
            disc.localScale = new Vector3(width, halfThickness, width);
        }

        // Scattered, but off the paths and not on top of each other.
        private void PlantTrees(Transform park, Vector2 half, Random random)
        {
            List<Vector2> planted = new List<Vector2>();
            for (int attempt = 0; attempt < 500 && planted.Count < ParkTrees; attempt++)
            {
                Vector2 spot = new Vector2(Mathf.Lerp(1.8f - half.x, half.x - 1.8f, (float)random.NextDouble()),
                    Mathf.Lerp(1.8f - half.y, half.y - 1.8f, (float)random.NextDouble()));
                if (Mathf.Abs(spot.x) < 2.5f || Mathf.Abs(spot.y) < 2.5f) continue;
                if (Mathf.Abs(spot.x) < 6.5f && Mathf.Abs(spot.y) < 6.5f) continue;
                if (planted.Any(other => (other - spot).sqrMagnitude < 16f)) continue;

                planted.Add(spot);
                CreateTree(park, new Vector3(spot.x, 0f, spot.y), 1f + (float)random.NextDouble() * 0.5f);
            }
        }

        private static Transform CreateGroup(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localRotation = rotation;
            return group;
        }
    }
}
