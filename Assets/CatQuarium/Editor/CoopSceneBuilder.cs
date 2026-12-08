using CatQuarium.Building;
using CatQuarium.Fishing;
using CatQuarium.Save;
using CatQuarium.Stock;
using CatQuarium.Net;
using CatQuarium.World;
using FishNet.Component.Spawning;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Managing.Transporting;
using FishNet.Object;
using FishNet.Transporting.Tugboat;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Adds the networking objects, player start points and connection menu to the open scene.
    internal static class CoopSceneBuilder
    {
        private const string PrefabCollectionPath = "Assets/DefaultPrefabObjects.asset";
        private const float StartSpacing = 2f;

        internal static void Build(CoopSO coop, TownSO town, ReserveHeightmap heightmap, NetworkObject player,
            BuildCatalogSO catalog, ProductCatalogSO products, FishingSO fishing)
        {
            GameSave save = CreateNetworkManager(coop, player, CreateStartPoints(coop, town, heightmap));
            Set(save, "catalog", catalog);
            Set(save, "products", products);
            Set(save, "fishing", fishing);
            CreateMenu(coop, town);
        }

        private static Transform[] CreateStartPoints(CoopSO coop, TownSO town, ReserveHeightmap heightmap)
        {
            Transform parent = new GameObject("StartPoints").transform;
            Quaternion facing = Quaternion.Euler(0f, town.SpawnYaw, 0f);
            Transform[] points = new Transform[coop.MaxPlayers];
            for (int i = 0; i < points.Length; i++)
            {
                // Side by side, so nobody starts inside or in front of another cat.
                Vector3 offset = facing * Vector3.right * ((i - (points.Length - 1) * 0.5f) * StartSpacing);
                Vector2 position = town.SpawnPosition + new Vector2(offset.x, offset.z);
                Transform point = new GameObject($"Start{i + 1}").transform;
                point.SetParent(parent);
                point.SetPositionAndRotation(
                    new Vector3(position.x, heightmap.GroundHeight(position.x, position.y) + 0.2f, position.y),
                    facing);
                points[i] = point;
            }

            return points;
        }

        private static GameSave CreateNetworkManager(CoopSO coop, NetworkObject player, Transform[] startPoints)
        {
            GameObject managerObject = new GameObject("NetworkManager");
            NetworkManager manager = managerObject.AddComponent<NetworkManager>();
            manager.SpawnablePrefabs = AssetDatabase.LoadAssetAtPath<PrefabObjects>(PrefabCollectionPath);

            Tugboat transport = managerObject.AddComponent<Tugboat>();
            transport.SetMaximumClients(coop.MaxPlayers);
            transport.SetPort(coop.Port);
            managerObject.AddComponent<TransportManager>().Transport = transport;

            PlayerSpawner spawner = managerObject.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(player);
            spawner.Spawns = startPoints;
            managerObject.AddComponent<FishBucketStore>();
            return managerObject.AddComponent<GameSave>();
        }

        private static void CreateMenu(CoopSO coop, TownSO town)
        {
            GameObject menuCamera = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
            Vector3 centre = new Vector3(town.Centre.x, town.GroundLevel, town.Centre.y);
            menuCamera.transform.position = centre + new Vector3(70f, 55f, -80f);
            menuCamera.transform.LookAt(centre);
            menuCamera.GetComponent<Camera>().farClipPlane = 1500f;

            GameObject menuObject = new GameObject("ConnectionMenu");
            UIDocument document = AddDocument(menuObject, "ConnectionMenu");
            ConnectionMenu menu = menuObject.AddComponent<ConnectionMenu>();
            Set(menu, "config", coop);
            Set(menu, "document", document);
            Set(menu, "menuCamera", menuCamera);
        }
    }
}
