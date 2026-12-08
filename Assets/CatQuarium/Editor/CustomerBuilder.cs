using System.Collections.Generic;
using System.Linq;
using CatQuarium.Building;
using CatQuarium.Cleaning;
using CatQuarium.Customers;
using CatQuarium.Fishing;
using CatQuarium.Shop;
using CatQuarium.Stock;
using CatQuarium.UI;
using CatQuarium.World;
using FishNet.Component.Transforming;
using FishNet.Object;
using Unity.Behavior;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Builds the customer prefab and sets up where customers come from.
    internal static class CustomerBuilder
    {
        // Made once and edited by hand in the Behavior editor, so a build only ever reads it.
        private const string GraphPath = Root + "/Config/CustomerVisit.asset";
        private const float StreetDistance = 14f;
        private const float PavementDistance = 1.8f;

        /// Call after the NavMesh is baked and the shop sign exists.
        internal static void Build(CustomerSO config, TownSO town, ReserveHeightmap heightmap, BuildCatalogSO catalog,
            ProductCatalogSO products, FishingSO fishing)
        {
            NetworkObject prefab = CreatePrefab(config, catalog, products, fishing);

            // A scene object, so FishNet spawns it with the session.
            CustomerSpawner spawner = new GameObject("CustomerSpawner", typeof(NetworkObject))
                .AddComponent<CustomerSpawner>();
            Set(spawner, "config", config);
            Set(spawner, "prefab", prefab);
            Set(spawner, "sign", Object.FindAnyObjectByType<ShopSign>());
            SetArray(spawner, "points", CreateSpawnPoints(town, heightmap));
        }

        // Along the pavement in front of the shop, one each way.
        private static List<Object> CreateSpawnPoints(TownSO town, ReserveHeightmap heightmap)
        {
            TownBuilding shop = town.Buildings.First(building => building.Enterable);
            Vector2 facing = new Vector2(shop.Facing.x, shop.Facing.y);
            Vector2 along = new Vector2(-facing.y, facing.x);
            Vector2 door = town.Centre + shop.Offset + facing * (shop.Size.z * 0.5f + PavementDistance);

            Transform parent = new GameObject("CustomerSpawnPoints").transform;
            List<Object> points = new List<Object>();
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 at = door + along * (side * StreetDistance);
                Transform point = new GameObject("Point").transform;
                point.SetParent(parent);
                point.position = new Vector3(at.x, heightmap.GroundHeight(at.x, at.y), at.y);
                points.Add(point);
                if (!NavMesh.SamplePosition(point.position, out _, 1f, NavMesh.AllAreas))
                {
                    Debug.LogError($"Customers have nowhere to stand at {point.position}.");
                }
            }

            return points;
        }

        private static NetworkObject CreatePrefab(CustomerSO config, BuildCatalogSO catalog, ProductCatalogSO products,
            FishingSO fishing)
        {
            GameObject root = new GameObject("Customer", typeof(NetworkObject));
            CreateCatFigure("Body", root.transform, CreateLitMaterial("CustomerFur", config.FurColour));

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.4f;
            agent.angularSpeed = 360f;
            agent.stoppingDistance = 0.1f;
            // Only the host moves it.
            agent.enabled = false;

            NetworkTransform sync = root.AddComponent<NetworkTransform>();
            Set(sync, "_clientAuthoritative", false);
            Set(sync, "_synchronizeScale", false);

            // To be aimed at, without blocking anyone.
            CapsuleCollider touch = root.AddComponent<CapsuleCollider>();
            touch.isTrigger = true;
            touch.center = new Vector3(0f, 0.75f, 0f);
            touch.height = 1.5f;
            touch.radius = 0.35f;

            BehaviorGraphAgent brain = root.AddComponent<BehaviorGraphAgent>();
            Set(brain, "m_Graph", LoadGraph());
            brain.enabled = false;

            root.AddComponent<DirtTracker>();

            Customer customer = root.AddComponent<Customer>();
            Set(customer, "config", config);
            Set(customer, "products", products);
            Set(customer, "fishing", fishing);
            Set(customer, "building", catalog);
            Set(customer, "agent", agent);
            Set(customer, "brain", brain);

            Transform carry = new GameObject("CarryPoint").transform;
            carry.SetParent(root.transform, false);
            carry.localPosition = new Vector3(0f, 0.65f, 0.4f);

            DocumentLabel bubbleText = CreateWorldText("Bubble", root.transform, new Vector3(0f, 2.05f, 0f),
                Quaternion.identity, new Vector2(1.6f, 0.9f), 280f);

            CustomerDisplay display = root.AddComponent<CustomerDisplay>();
            Set(display, "customer", customer);
            Set(display, "products", products);
            Set(display, "fishing", fishing);
            Set(display, "carryPoint", carry);
            Set(display, "fishBag", CreateFishBag());
            Set(display, "bubble", bubbleText.gameObject);
            Set(display, "bubbleDocument", bubbleText.GetComponent<UIDocument>());
            Set(display, "bubbleText", bubbleText);
            bubbleText.gameObject.SetActive(false);

            return SaveNetworkPrefab(root, Root + "/Generated/Customer.prefab");
        }

        private static Object LoadGraph()
        {
            BehaviorGraph graph = AssetDatabase.LoadAllAssetsAtPath(GraphPath).OfType<BehaviorGraph>().FirstOrDefault();
            if (graph == null)
            {
                Debug.LogError($"The customer behaviour graph is missing: {GraphPath}. Restore it from source control.");
            }

            return graph;
        }

        private static GameObject CreateFishBag()
        {
            GameObject root = new GameObject("FishBag");
            Material water = CreateTransparentMaterial("BagWater", new Color(0.55f, 0.8f, 1f, 0.35f), 0.9f);
            Material skin = CreateLitMaterial("BagFish", Color.white);

            Transform fish = new GameObject("Fish").transform;
            fish.SetParent(root.transform, false);
            fish.localPosition = new Vector3(0f, 0.09f, 0f);
            Transform body = CreateProp("Body", PrimitiveType.Sphere, fish, skin);
            body.localScale = new Vector3(0.11f, 0.07f, 0.05f);
            Transform tail = CreateProp("Tail", PrimitiveType.Cube, fish, skin);
            tail.localPosition = new Vector3(-0.065f, 0f, 0f);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tail.localScale = new Vector3(0.035f, 0.035f, 0.012f);

            CreateBox("Bag", root.transform, water, new Vector3(0f, 0.11f, 0f), new Vector3(0.2f, 0.22f, 0.14f));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Generated/FishBag.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
