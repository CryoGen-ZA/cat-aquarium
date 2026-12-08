using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CatQuarium.Building;
using CatQuarium.Cleaning;
using CatQuarium.Customers;
using CatQuarium.Day;
using CatQuarium.Economy;
using CatQuarium.Equipment;
using CatQuarium.Fishing;
using CatQuarium.Net;
using CatQuarium.Npc;
using CatQuarium.Stock;
using CatQuarium.Upgrades;
using CatQuarium.Vehicles;
using CatQuarium.Player;
using CatQuarium.World;
using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// <summary>
    /// Generates the fishing reserve scene. Config assets are created once and then left alone;
    /// the terrain, meshes, materials and scene are regenerated on every build.
    /// </summary>
    public static class ReserveSceneBuilder
    {
        private const string ConfigFolder = Root + "/Config";
        private const string FishFolder = ConfigFolder + "/Fish";
        private const string GeneratedFolder = Root + "/Generated";
        private const string ScenePath = Root + "/Scenes/FishingReserve.unity";
        private const int IgnoreRaycastLayer = 2;
        private const int WaterLayer = 4;
        private const int LakeSegments = 64;
        private const float MoonSize = 28f;

        [MenuItem("Cat-Quarium/Build Fishing Reserve")]
        private static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// Builds and saves the scene, discarding unsaved changes in open scenes.
        public static void Build()
        {
            EnsureFolder(ConfigFolder);
            EnsureFolder(FishFolder);
            EnsureFolder(GeneratedFolder);
            EnsureFolder(Root + "/Scenes");

            // Created before loading assets, because replacing the scene unloads unreferenced ones.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ReserveTerrainSO terrain = LoadOrCreate<ReserveTerrainSO>(ConfigFolder + "/ReserveTerrain.asset");
            PlayerMovementSO movement = LoadOrCreate<PlayerMovementSO>(ConfigFolder + "/PlayerMovement.asset");
            FishingSO fishing = LoadOrCreateFishing();
            UpgradeCatalogSO upgrades = LoadOrCreate<UpgradeCatalogSO>(ConfigFolder + "/Upgrades.asset");
            TownSO town = LoadOrCreateTown(terrain);
            ReserveHeightmap heightmap = new ReserveHeightmap(terrain, town);

            CreateLighting();
            CreateTerrain(terrain, town, heightmap);
            CreateWater(terrain, heightmap);
            CreateBoundaries(terrain);
            EquipmentCatalogSO equipment = EquipmentPrefabBuilder.Build(out EquipmentSO rod, out EquipmentSO mop);
            new TownBuilder(town, heightmap, rod, mop).Build();
            new StreetBuilder(town).Build();
            ProductCatalogSO products = StockPrefabBuilder.Build();
            ComputerBuilder.Build(products);
            BuildCatalogSO catalog = BuildingPrefabBuilder.Build(fishing, products);
            NetworkObject player = new PlayerPrefabBuilder(movement, fishing, catalog, products, equipment, rod, mop,
                upgrades).Build();
            CoopSO coop = LoadOrCreate<CoopSO>(ConfigFolder + "/Coop.asset");
            CoopSceneBuilder.Build(coop, town, heightmap, player, catalog, products, fishing);
            BicycleBuilder.Build(LoadOrCreate<BicycleSO>(ConfigFolder + "/Bicycle.asset"), coop, town, heightmap);
            DayCycle cycle = CreateDayCycle(LoadOrCreate<DaySO>(ConfigFolder + "/Day.asset"));
            ShopSignBuilder.Build(town, heightmap, cycle);
            Set(Object.FindAnyObjectByType<StreetLamps>(), "cycle", cycle);
            TownNpcBuilder.Build(LoadOrCreate<TownNpcSO>(ConfigFolder + "/TownNpc.asset"), town);
            CreateBusinessAccount(LoadOrCreate<EconomySO>(ConfigFolder + "/Economy.asset"), upgrades);
            DirtBuilder.Build(LoadOrCreate<DirtSO>(ConfigFolder + "/Dirt.asset"), mop);
            CustomerBuilder.Build(LoadOrCreate<CustomerSO>(ConfigFolder + "/Customers.asset"), town, heightmap,
                catalog, products, fishing);
            LightingSetupBuilder.Build();

            AssetDatabase.SaveAssets();
            RefreshNetworkPrefabs();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
            AssignSceneIds();
            AddToBuildSettings();
            Debug.Log($"Fishing reserve built at {ScenePath}. Bake its bounce light with Cat-Quarium > Bake Lighting.");
        }

        // Overwriting a networked prefab clears the id clients match it by; FishNet only restores it on a refresh.
        private static void RefreshNetworkPrefabs()
        {
            if (!EditorApplication.ExecuteMenuItem("Tools/Fish-Networking/Utility/Refresh Default Prefabs"))
            {
                Debug.LogError("Could not refresh FishNet's prefab list.");
            }
        }

        // FishNet matches scene objects across machines by an id it can only make once the scene has a path. Its own
        // triggers do not run for a scene built by script, and the method that makes the ids is internal.
        private static void AssignSceneIds()
        {
            MethodInfo create = typeof(NetworkObject).GetMethod("CreateSceneId",
                BindingFlags.NonPublic | BindingFlags.Static);
            if (create == null)
            {
                Debug.LogError("FishNet's scene id method is gone. Use Tools > Fish-Networking > Utility > "
                    + "Reserialize NetworkObjects on the scene.");
                return;
            }

            Scene scene = EditorSceneManager.GetActiveScene();
            create.Invoke(null, new object[] { scene, false, 0 });
            EditorSceneManager.SaveScene(scene);
        }

        private static void CreateLighting()
        {
            GameObject sun = new GameObject("Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);

            RenderSettings.sun = light;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.6f, 0.7f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.18f);
        }

        // Off until the day cycle brings it up at dusk.
        private static void CreateMoon(DayLighting lighting)
        {
            Light light = new GameObject("Moon").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.enabled = false;

            Material face = CreateMaterial("Moon", "Universal Render Pipeline/Unlit", new Color(0.93f, 0.95f, 1f));
            Transform body = CreateProp("MoonBody", PrimitiveType.Sphere, light.transform, face);
            body.localScale = Vector3.one * MoonSize;
            Renderer picture = body.GetComponent<Renderer>();
            picture.shadowCastingMode = ShadowCastingMode.Off;
            picture.enabled = false;

            Set(lighting, "moon", light);
            Set(lighting, "moonBody", picture);
        }

        // A scene object, so FishNet spawns it with the session.
        private static DayCycle CreateDayCycle(DaySO config)
        {
            DayIconBuilder.Assign(config);
            GameObject cycleObject = new GameObject("DayCycle", typeof(NetworkObject));
            DayLighting lighting = cycleObject.AddComponent<DayLighting>();
            Set(lighting, "config", config);
            Set(lighting, "sun", RenderSettings.sun);
            CreateMoon(lighting);
            DayCycle cycle = cycleObject.AddComponent<DayCycle>();
            Set(cycle, "config", config);
            Set(cycle, "lighting", lighting);
            return cycle;
        }

        private static void CreateBusinessAccount(EconomySO config, UpgradeCatalogSO upgrades)
        {
            FinIconBuilder.Assign(config);
            GameObject accountObject = new GameObject("BusinessAccount", typeof(NetworkObject));
            Set(accountObject.AddComponent<BusinessAccount>(), "config", config);
            Set(accountObject.AddComponent<PriceList>(), "config", config);
            Set(accountObject.AddComponent<BusinessUpgrades>(), "catalog", upgrades);
        }

        private static void CreateTerrain(ReserveTerrainSO settings, TownSO town, ReserveHeightmap heightmap)
        {
            TerrainData data = new TerrainData { heightmapResolution = settings.HeightmapResolution };
            data.size = new Vector3(settings.Size, settings.Height, settings.Size);

            int resolution = data.heightmapResolution;
            float step = settings.Size / (resolution - 1);
            float[,] heights = new float[resolution, resolution];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    heights[z, x] = heightmap.GroundHeight(x * step, z * step) / settings.Height;
                }
            }

            data.SetHeights(0, 0, heights);
            SaveGenerated(data, "ReserveTerrain.asset");

            data.terrainLayers = new[]
            {
                CreateLayer("Sand", new Color(0.76f, 0.68f, 0.48f)),
                CreateLayer("Grass", new Color(0.3f, 0.48f, 0.2f)),
                CreateLayer("Rock", new Color(0.42f, 0.4f, 0.37f)),
                CreateLayer("Path", new Color(0.55f, 0.4f, 0.24f))
            };
            Paint(data, settings, town);

            GameObject terrain = Terrain.CreateTerrainGameObject(data);
            terrain.name = "Terrain";
        }

        private static void Paint(TerrainData data, ReserveTerrainSO settings, TownSO town)
        {
            int resolution = data.alphamapResolution;
            float[,,] weights = new float[resolution, resolution, data.alphamapLayers];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (resolution - 1f);
                    float v = z / (resolution - 1f);
                    float height = data.GetInterpolatedHeight(u, v);
                    float rock = Mathf.InverseLerp(28f, 40f, data.GetSteepness(u, v));
                    float sand = 1f - Mathf.InverseLerp(settings.SeaLevel + 0.6f, settings.SeaLevel + 1.8f, height);
                    // Lake and river beds sit above sea level, so they get sand from their own depth.
                    Vector2 position = new Vector2(u, v) * settings.Size;
                    if (Vector2.Distance(position, settings.LakeCentre) < settings.LakeRadius + 2f)
                    {
                        sand = 1f;
                    }

                    sand *= 1f - rock;
                    float[] blend = { sand, 1f - sand - rock, rock, 0f };
                    int paved = PavedLayer(town, position);
                    for (int layer = 0; layer < blend.Length; layer++)
                    {
                        weights[z, x, layer] = paved < 0 ? blend[layer] : layer == paved ? 1f : 0f;
                    }
                }
            }

            data.SetAlphamaps(0, 0, weights);
        }

        // Layer index of the reserve path at a position, or -1 for open ground. Streets are laid over the terrain.
        private static int PavedLayer(TownSO town, Vector2 position)
        {
            const int pathLayer = 3;
            float halfPath = town.PathWidth * 0.5f;
            bool onPath = Polyline.SqrDistance(town.PathPoints, position, out _, out _) < halfPath * halfPath;
            return onPath ? pathLayer : -1;
        }

        private static TerrainLayer CreateLayer(string name, Color colour)
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name };
            System.Random random = new System.Random(name.Length);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = colour * Mathf.Lerp(0.9f, 1.1f, (float)random.NextDouble());
                // Terrain reads albedo alpha as smoothness.
                pixels[i].a = 0f;
            }

            texture.SetPixels(pixels);
            texture.Apply();
            SaveGenerated(texture, name + "Texture.asset");

            TerrainLayer layer = new TerrainLayer { diffuseTexture = texture, tileSize = new Vector2(6f, 6f) };
            SaveGenerated(layer, name + ".terrainlayer");
            return layer;
        }

        private static void CreateWater(ReserveTerrainSO settings, ReserveHeightmap heightmap)
        {
            Transform parent = new GameObject("Water").transform;
            Material material = CreateTransparentMaterial("Water", new Color(0.08f, 0.38f, 0.55f, 0.75f), 0.9f);

            CreateWaterBody(parent, WaterType.Ocean, material, OceanMesh(settings));
            CreateWaterBody(parent, WaterType.Lake, material, LakeMesh(settings));
            CreateWaterBody(parent, WaterType.River, material, RiverMesh(settings, heightmap));
        }

        private static void CreateWaterBody(Transform parent, WaterType type, Material material, Mesh mesh)
        {
            mesh.name = type.ToString();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveGenerated(mesh, type + "Mesh.asset");

            GameObject water = new GameObject(type.ToString()) { layer = WaterLayer };
            water.transform.SetParent(parent);
            water.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            water.AddComponent<MeshCollider>().sharedMesh = mesh;
            Set(water.AddComponent<WaterBody>(), "type", (int)type);
        }

        private static Mesh OceanMesh(ReserveTerrainSO settings)
        {
            const float reach = 1500f;
            // Physics queries on mesh colliders lose accuracy with very large triangles.
            const float maxCellSize = 200f;
            float north = settings.CoastZ + settings.CoastWobble + 5f;
            float width = settings.Size + reach * 2f;
            float length = north + reach;
            int columns = Mathf.CeilToInt(width / maxCellSize);
            int rows = Mathf.CeilToInt(length / maxCellSize);

            Vector3[] vertices = new Vector3[(columns + 1) * (rows + 1)];
            List<int> triangles = new List<int>();
            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= columns; column++)
                {
                    int index = row * (columns + 1) + column;
                    vertices[index] = new Vector3(-reach + width * column / columns, settings.SeaLevel,
                        -reach + length * row / rows);
                    if (row == rows || column == columns) continue;

                    int above = index + columns + 1;
                    triangles.AddRange(new[] { index, above, above + 1, index, above + 1, index + 1 });
                }
            }

            return new Mesh { vertices = vertices, triangles = triangles.ToArray() };
        }

        private static Mesh LakeMesh(ReserveTerrainSO settings)
        {
            Vector3 centre = new Vector3(settings.LakeCentre.x, settings.LakeLevel, settings.LakeCentre.y);
            float radius = settings.LakeRadius + ReserveHeightmap.LakeSurfaceMargin;
            Vector3[] vertices = new Vector3[LakeSegments + 1];
            int[] triangles = new int[LakeSegments * 3];
            vertices[0] = centre;
            for (int i = 0; i < LakeSegments; i++)
            {
                float angle = i * Mathf.PI * 2f / LakeSegments;
                vertices[i + 1] = centre + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * radius;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % LakeSegments + 1;
            }

            return new Mesh { vertices = vertices, triangles = triangles };
        }

        private static Mesh RiverMesh(ReserveTerrainSO settings, ReserveHeightmap heightmap)
        {
            IReadOnlyList<Vector2> points = heightmap.RiverPath;
            int first = heightmap.RiverOutletIndex;
            float halfWidth = settings.RiverWidth * 0.5f + 1f;
            Vector3[] vertices = new Vector3[(points.Count - first) * 2];
            List<int> triangles = new List<int>();
            for (int i = first; i < points.Count; i++)
            {
                Vector2 direction = (points[Mathf.Min(i + 1, points.Count - 1)] - points[Mathf.Max(i - 1, 0)])
                    .normalized;
                Vector2 side = new Vector2(-direction.y, direction.x) * halfWidth;
                float y = heightmap.RiverSurfaceAtPoint(i);
                int vertex = (i - first) * 2;
                bool atOutlet = i == first;
                vertices[vertex] = RiverVertex(settings, points[i] + side, y, atOutlet);
                vertices[vertex + 1] = RiverVertex(settings, points[i] - side, y, atOutlet);

                if (i == first) continue;

                int start = vertex - 2;
                triangles.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
            }

            return new Mesh { vertices = vertices, triangles = triangles.ToArray() };
        }

        // The ribbon starts on the lake's edge and stays out of it: a gap shows the bed, an overlap shows twice.
        private static Vector3 RiverVertex(ReserveTerrainSO settings, Vector2 point, float y, bool atOutlet)
        {
            Vector2 fromLake = point - settings.LakeCentre;
            float edge = settings.LakeRadius + ReserveHeightmap.LakeSurfaceMargin;
            if (atOutlet || fromLake.sqrMagnitude < edge * edge)
            {
                point = settings.LakeCentre + fromLake.normalized * edge;
            }

            return new Vector3(point.x, y, point.y);
        }

        private static void CreateBoundaries(ReserveTerrainSO settings)
        {
            Transform parent = new GameObject("Boundaries").transform;
            float size = settings.Size;
            float half = size * 0.5f;
            float height = settings.Height * 2f;
            Vector3 alongX = new Vector3(size, height, 1f);
            Vector3 alongZ = new Vector3(1f, height, size);

            CreateWall(parent, new Vector3(half, settings.Height, 0f), alongX);
            CreateWall(parent, new Vector3(half, settings.Height, size), alongX);
            CreateWall(parent, new Vector3(0f, settings.Height, half), alongZ);
            CreateWall(parent, new Vector3(size, settings.Height, half), alongZ);
        }

        private static void CreateWall(Transform parent, Vector3 position, Vector3 size)
        {
            GameObject wall = new GameObject("Wall") { layer = IgnoreRaycastLayer };
            wall.transform.SetParent(parent);
            wall.transform.position = position;
            wall.AddComponent<BoxCollider>().size = size;
        }

        private static TownSO LoadOrCreateTown(ReserveTerrainSO terrain)
        {
            string path = ConfigFolder + "/Town.asset";
            TownSO existing = AssetDatabase.LoadAssetAtPath<TownSO>(path);
            if (existing != null) return existing;

            TownSO town = ScriptableObject.CreateInstance<TownSO>();
            AssetDatabase.CreateAsset(town, path);
            Set(town, "terrain", terrain);
            return town;
        }

        private static FishingSO LoadOrCreateFishing()
        {
            string path = ConfigFolder + "/Fishing.asset";
            FishingSO existing = AssetDatabase.LoadAssetAtPath<FishingSO>(path);
            if (existing != null) return existing;

            FishSO[] fish =
            {
                CreateFish("Clownfish", WaterType.Ocean, 3f, 0.8f, 20, 3,
                    new Color(1f, 0.45f, 0.1f)),
                CreateFish("Royal Gramma", WaterType.Ocean, 2f, 0.9f, 25, 3,
                    new Color(0.6f, 0.2f, 0.8f), FishRarity.Rare),
                CreateFish("Yellowtail Damselfish", WaterType.Ocean, 3f, 1f, 15, 2,
                    new Color(0.15f, 0.35f, 0.95f)),
                CreateFish("Firefish Goby", WaterType.Ocean, 1f, 1.1f, 30, 3,
                    new Color(0.95f, 0.25f, 0.2f), FishRarity.Legendary),
                CreateFish("Neon Tetra", WaterType.River, 3f, 0.6f, 8, 1,
                    new Color(0.1f, 0.85f, 0.95f)),
                CreateFish("Zebra Danio", WaterType.River, 3f, 0.7f, 6, 1,
                    new Color(0.75f, 0.78f, 0.85f)),
                CreateFish("Cherry Barb", WaterType.River, 2f, 0.8f, 10, 2,
                    new Color(0.8f, 0.1f, 0.15f), FishRarity.Rare),
                CreateFish("Corydoras", WaterType.River, 1f, 1.1f, 15, 2,
                    new Color(0.55f, 0.45f, 0.3f), FishRarity.Epic),
                CreateFish("Goldfish", WaterType.Lake, 3f, 0.9f, 12, 6,
                    new Color(1f, 0.65f, 0.05f)),
                CreateFish("Guppy", WaterType.Lake, 3f, 0.6f, 6, 1,
                    new Color(0.5f, 0.9f, 0.35f)),
                CreateFish("Dwarf Gourami", WaterType.Lake, 2f, 0.8f, 15, 3,
                    new Color(0.95f, 0.45f, 0.55f), FishRarity.Rare),
                CreateFish("Yellow Lab Cichlid", WaterType.Lake, 1f, 1.2f, 25, 4,
                    new Color(1f, 0.9f, 0.1f), FishRarity.Epic)
            };

            FishingSO fishing = ScriptableObject.CreateInstance<FishingSO>();
            SerializedObject serialized = new SerializedObject(fishing);
            SerializedProperty list = serialized.FindProperty("fish");
            list.arraySize = fish.Length;
            for (int i = 0; i < fish.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = fish[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(fishing, path);
            return fishing;
        }

        private static FishSO CreateFish(string name, WaterType water, float rarity, float strength, int price,
            int space, Color colour, FishRarity tier = FishRarity.Common)
        {
            string path = $"{FishFolder}/{name.Replace(" ", string.Empty)}.asset";
            FishSO existing = AssetDatabase.LoadAssetAtPath<FishSO>(path);
            if (existing != null) return existing;

            FishSO fish = ScriptableObject.CreateInstance<FishSO>();
            SerializedObject serialized = new SerializedObject(fish);
            serialized.FindProperty("displayName").stringValue = name;
            serialized.FindProperty("water").intValue = (int)water;
            serialized.FindProperty("rarity").intValue = (int)tier;
            serialized.FindProperty("rarityWeight").floatValue = rarity;
            serialized.FindProperty("strength").floatValue = strength;
            serialized.FindProperty("defaultPrice").intValue = price;
            serialized.FindProperty("tankSpace").intValue = space;
            serialized.FindProperty("colour").colorValue = colour;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(fish, path);
            return fish;
        }

        private static void AddToBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(scene => scene.path == ScenePath)) return;

            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
