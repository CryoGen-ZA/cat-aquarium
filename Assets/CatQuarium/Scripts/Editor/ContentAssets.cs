using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// Finds assets of the game by name, so that tools and tests need not know which folder each is kept in.
    public static class ContentAssets
    {
        private const string Folder = "Assets/CatQuarium/Content";

        /// <returns>The asset of this type with exactly this file name, or null.</returns>
        public static T Find<T>(string name) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:{typeof(T).Name}", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != name) continue;

                T asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) return asset;
            }

            return null;
        }
    }
}
