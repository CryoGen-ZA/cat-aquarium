using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor.Items
{
    /// <summary>
    /// One thing the item editor lists: a whole asset, such as a product, or one element of a list inside an asset,
    /// such as an upgrade tier.
    /// </summary>
    public class ItemEntry
    {
        /// The asset holding it.
        public Object Asset;
        /// The path to its element within the asset, or empty if it is the whole asset.
        public string Element = string.Empty;
        /// Shown above it in the list, or null.
        public string Group;

        public bool IsElement => Element.Length > 0;

        /// A field of the item, or null if it has none of that name.
        public SerializedProperty Find(SerializedObject asset, string field)
        {
            return asset.FindProperty(IsElement ? $"{Element}.{field}" : field);
        }

        /// What the item is called in game.
        public string NameIn(SerializedObject asset)
        {
            SerializedProperty name = Find(asset, "displayName") ?? Find(asset, "name");
            return name != null && !string.IsNullOrWhiteSpace(name.stringValue) ? name.stringValue : Asset.name;
        }
    }
}
