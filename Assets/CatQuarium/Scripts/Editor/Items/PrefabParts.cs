using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor.Items
{
    /// The meshes and materials inside a prefab, read and changed without opening it.
    public static class PrefabParts
    {
        /// Every mesh in the prefab, in an order the setters understand.
        public static MeshFilter[] Of(GameObject prefab)
        {
            return prefab.GetComponentsInChildren<MeshFilter>(true);
        }

        public static void SetMesh(GameObject prefab, int part, Mesh mesh)
        {
            Change(prefab, part, filter => filter.sharedMesh = mesh);
        }

        public static void SetMaterial(GameObject prefab, int part, int slot, Material material)
        {
            Change(prefab, part, filter =>
            {
                Renderer renderer = filter.GetComponent<Renderer>();
                Material[] materials = renderer.sharedMaterials;
                materials[slot] = material;
                renderer.sharedMaterials = materials;
            });
        }

        private static void Change(GameObject prefab, int part, System.Action<MeshFilter> change)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                change(Of(contents)[part]);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }
}
