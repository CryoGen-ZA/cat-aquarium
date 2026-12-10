using System.Collections.Generic;
using CatQuarium.Shop.Upgrades;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Editor
{
    /// Bakes the open scene's NavMesh, which the townsfolk and customers walk on.
    internal static class NavMeshBaker
    {
        [MenuItem("Cat-Quarium/Bake NavMesh")]
        internal static void Bake()
        {
            if (EditorApplication.isPlaying) return;

            NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface == null)
            {
                Debug.LogError("Open a scene with a NavMeshSurface to bake it.");
                return;
            }

            // Baked as if the whole shop were open; what is not yet bought cuts the mesh while it stands.
            List<GameObject> barriers = new List<GameObject>();
            foreach (UpgradeGate gate in Object.FindObjectsByType<UpgradeGate>())
            {
                gate.GetBarriers(barriers);
            }

            barriers.RemoveAll(barrier => !barrier.activeSelf);
            string path = surface.navMeshData != null ? AssetDatabase.GetAssetPath(surface.navMeshData) : string.Empty;
            barriers.ForEach(barrier => barrier.SetActive(false));
            try
            {
                surface.BuildNavMesh();
            }
            finally
            {
                barriers.ForEach(barrier => barrier.SetActive(true));
            }

            Save(surface.navMeshData, string.IsNullOrEmpty(path)
                ? "Assets/CatQuarium/Content/Environment/World/Config/TownNavMesh.asset"
                : path);
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            EditorSceneManager.SaveScene(surface.gameObject.scene);
        }

        private static void Save(NavMeshData data, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
        }
    }
}
