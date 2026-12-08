using System.Collections.Generic;
using CatQuarium.Upgrades;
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
    /// Bakes the town's NavMesh and puts the townsfolk on its pavements.
    internal static class TownNpcBuilder
    {
        private const int DefaultLayer = 0;
        private const float BakeHeight = 12f;

        /// Call once everything that never moves is in the scene, as the bake takes in what is there.
        internal static void Build(TownNpcSO config, TownSO town)
        {
            Vector3 centre = new Vector3(town.Centre.x, town.GroundLevel, town.Centre.y);
            // Baked as if the whole shop were open; what is not yet bought cuts the mesh while it stands.
            List<GameObject> barriers = new List<GameObject>();
            foreach (UpgradeGate gate in Object.FindObjectsByType<UpgradeGate>())
            {
                gate.GetBarriers(barriers);
            }

            barriers.ForEach(barrier => barrier.SetActive(false));
            BakeNavMesh(town, centre);
            barriers.ForEach(barrier => barrier.SetActive(true));
            BuildArea shop = Object.FindAnyObjectByType<BuildArea>();
            Vector3 start = new Vector3(town.SpawnPosition.x, town.GroundLevel, town.SpawnPosition.y);
            CheckShopReachable(start, shop);

            Material fur = CreateLitMaterial("NpcFur", config.FurColour);
            Transform parent = new GameObject("Townsfolk").transform;
            System.Random random = new System.Random(11);
            int footPaths = NavMesh.AllAreas & ~(1 << NavMesh.GetAreaFromName(StreetBuilder.RoadArea))
                & ~(1 << NavMesh.GetAreaFromName(TownBuilder.ShopArea));
            NavMeshPath path = new NavMeshPath();
            int placed = 0;
            for (int attempt = 0; attempt < 1000 && placed < config.Count; attempt++)
            {
                Vector3 wanted = TownNpc.PointInCircle(centre, config.WanderRadius, (float)random.NextDouble(),
                    (float)random.NextDouble());
                // On foot paths only, and not on a roof or shut in somewhere.
                if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1f, footPaths)) continue;
                if (!NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path)
                    || path.status != NavMeshPathStatus.PathComplete) continue;

                CreateNpc(parent, hit.position, config, town, fur);
                placed++;
            }

            if (placed < config.Count)
            {
                Debug.LogError($"Only {placed} of {config.Count} townsfolk found somewhere to stand.");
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

        private static void CheckShopReachable(Vector3 start, BuildArea shop)
        {
            NavMeshPath path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start, shop.PointAt(Vector2.one * 0.5f), NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogError("Customers cannot walk from the street into the shop.");
            }
        }

        // Scene objects, so FishNet spawns them with the session.
        private static void CreateNpc(Transform parent, Vector3 position, TownNpcSO config, TownSO town,
            Material fur)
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
            Set(npc, "agent", agent);
        }
    }
}
