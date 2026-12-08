using CatQuarium.Building;
using CatQuarium.Npc;
using CatQuarium.World;
using FishNet.Component.Transforming;
using FishNet.Object;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Bakes the town's NavMesh and puts the townsfolk on the square.
    internal static class TownNpcBuilder
    {
        private const int DefaultLayer = 0;
        private const float BakeHeight = 12f;

        /// Call once everything that never moves is in the scene, as the bake takes in what is there.
        internal static void Build(TownNpcSO config, TownSO town)
        {
            Vector3 centre = new Vector3(town.Centre.x, town.GroundLevel, town.Centre.y);
            BakeNavMesh(town, centre);
            BuildArea shop = Object.FindAnyObjectByType<BuildArea>();
            CheckShopReachable(centre, shop);

            Material fur = CreateLitMaterial("NpcFur", config.FurColour);
            Transform parent = new GameObject("Townsfolk").transform;
            for (int i = 0; i < config.Count; i++)
            {
                // Spaced around the square, clear of the well.
                Vector3 position = TownNpc.PointInCircle(centre, town.SquareRadius, (i + 0.5f) / config.Count, 0.5f);
                CreateNpc(parent, position, config, town, shop, fur);
            }
        }

        private static void BakeNavMesh(TownSO town, Vector3 centre)
        {
            NavMeshSurface surface = new GameObject("TownNavMesh").AddComponent<NavMeshSurface>();
            surface.transform.position = centre;
            surface.collectObjects = CollectObjects.Volume;
            surface.center = Vector3.zero;
            surface.size = new Vector3(town.FlatRadius * 2f, BakeHeight, town.FlatRadius * 2f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << DefaultLayer;
            surface.BuildNavMesh();
            SaveGenerated(surface.navMeshData, "TownNavMesh.asset");
        }

        private static void CheckShopReachable(Vector3 centre, BuildArea shop)
        {
            NavMeshPath path = new NavMeshPath();
            // West of the middle, where the well is not.
            Vector3 square = centre + Vector3.left * 3f;
            if (!NavMesh.CalculatePath(square, shop.PointAt(Vector2.one * 0.5f), NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogError("Townsfolk cannot walk from the square into the shop.");
            }
        }

        // Scene objects, so FishNet spawns them with the session.
        private static void CreateNpc(Transform parent, Vector3 position, TownNpcSO config, TownSO town,
            BuildArea shop, Material fur)
        {
            GameObject root = new GameObject("TownNpc", typeof(NetworkObject));
            root.transform.SetParent(parent);
            root.transform.position = position;
            CreateCatFigure("Body", root.transform, fur);

            NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1.4f;
            agent.angularSpeed = 360f;
            // Only the host moves it.
            agent.enabled = false;

            NetworkTransform sync = root.AddComponent<NetworkTransform>();
            Set(sync, "_clientAuthoritative", false);
            Set(sync, "_synchronizeScale", false);

            TownNpc npc = root.AddComponent<TownNpc>();
            Set(npc, "config", config);
            Set(npc, "town", town);
            Set(npc, "shop", shop);
            Set(npc, "agent", agent);
        }
    }
}
