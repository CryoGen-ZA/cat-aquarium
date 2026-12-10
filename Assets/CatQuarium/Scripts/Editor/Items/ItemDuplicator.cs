using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor.Items
{
    /// <summary>
    /// Makes a new item out of an existing one. The copy gets its own prefab, so changing its model leaves the original
    /// alone, and goes at the end of the catalog, since saves and co-op refer to items by their place in it.
    /// </summary>
    public static class ItemDuplicator
    {
        /// <summary>
        /// Copies an item that is an asset of its own.
        /// </summary>
        /// <param name="original">The item to copy.</param>
        /// <param name="displayName">What the copy is called in game. Its file is named after it.</param>
        /// <param name="catalog">The asset listing every such item.</param>
        /// <param name="list">The name of the catalog's list.</param>
        /// <param name="prefabField">The item's field holding its prefab, or null if it has none.</param>
        /// <returns>The copy.</returns>
        public static ScriptableObject Duplicate(ScriptableObject original, string displayName, Object catalog,
            string list, string prefabField)
        {
            string source = AssetDatabase.GetAssetPath(original);
            string fileName = FileName(displayName);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Path.GetDirectoryName(source)}/{fileName}.asset");
            AssetDatabase.CopyAsset(source, path);
            ScriptableObject copy = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);

            SerializedObject serialized = new SerializedObject(copy);
            serialized.FindProperty("displayName").stringValue = displayName;
            SerializedProperty prefab = prefabField != null ? serialized.FindProperty(prefabField) : null;
            if (prefab != null && prefab.objectReferenceValue != null)
            {
                prefab.objectReferenceValue = CopyPrefab(prefab.objectReferenceValue, copy.name, original, copy);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject listed = new SerializedObject(catalog);
            SerializedProperty items = listed.FindProperty(list);
            items.arraySize++;
            items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = copy;
            listed.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssetIfDirty(copy);
            AssetDatabase.SaveAssetIfDirty(catalog);
            return copy;
        }

        /// <summary>
        /// Copies an item that is one element of a list in a catalog, such as a rock for the display tank.
        /// </summary>
        /// <param name="catalog">The asset holding the list.</param>
        /// <param name="list">The name of the list. Its elements have an <c>id</c> and a <c>displayName</c>.</param>
        /// <param name="index">The element to copy.</param>
        /// <param name="displayName">What the copy is called in game. Its id is made from it.</param>
        /// <returns>The position of the copy, at the end of the list.</returns>
        public static int DuplicateElement(Object catalog, string list, int index, string displayName)
        {
            SerializedObject serialized = new SerializedObject(catalog);
            SerializedProperty items = serialized.FindProperty(list);
            string[] taken = Enumerable.Range(0, items.arraySize)
                .Select(i => items.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue).ToArray();

            items.GetArrayElementAtIndex(index).DuplicateCommand();
            int last = items.arraySize - 1;
            items.MoveArrayElement(index + 1, last);

            SerializedProperty copy = items.GetArrayElementAtIndex(last);
            string baseId = FileName(displayName).ToLowerInvariant();
            string id = baseId;
            for (int n = 2; taken.Contains(id); n++)
            {
                id = baseId + n;
            }

            copy.FindPropertyRelative("id").stringValue = id;
            copy.FindPropertyRelative("displayName").stringValue = displayName;
            SerializedProperty prefab = copy.FindPropertyRelative("prefab");
            if (prefab != null && prefab.objectReferenceValue != null)
            {
                prefab.objectReferenceValue = CopyPrefab(prefab.objectReferenceValue, FileName(displayName));
            }

            // The other looks belong to the original.
            copy.FindPropertyRelative("variants")?.ClearArray();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(catalog);
            return last;
        }

        // A name with only letters and digits, each word capitalised.
        private static string FileName(string displayName)
        {
            StringBuilder name = new StringBuilder();
            bool start = true;
            foreach (char letter in displayName)
            {
                if (!char.IsLetterOrDigit(letter))
                {
                    start = true;
                    continue;
                }

                name.Append(start ? char.ToUpperInvariant(letter) : letter);
                start = false;
            }

            return name.Length > 0 ? name.ToString() : "NewItem";
        }

        // Copies the prefab a field refers to, pointing anything in it that referred to one asset at another.
        private static Object CopyPrefab(Object reference, string fileName, Object from = null, Object to = null)
        {
            string source = AssetDatabase.GetAssetPath(reference);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Path.GetDirectoryName(source)}/{fileName}.prefab");
            AssetDatabase.CopyAsset(source, path);

            if (from != null)
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                foreach (Component component in contents.GetComponentsInChildren<Component>(true))
                {
                    Repoint(component, from, to);
                }

                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            // The field may hold the object itself or a component on it.
            return reference is Component component1 ? prefab.GetComponent(component1.GetType()) : (Object)prefab;
        }

        private static void Repoint(Component component, Object from, Object to)
        {
            if (component == null) return;

            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference
                    && property.objectReferenceValue == from)
                {
                    property.objectReferenceValue = to;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
