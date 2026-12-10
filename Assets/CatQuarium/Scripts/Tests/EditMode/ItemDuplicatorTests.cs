using CatQuarium.Aquatics.Tanks;
using CatQuarium.Editor.Items;
using CatQuarium.Shop.Building;
using FishNet.Object;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatQuarium.Tests.EditMode
{
    public class ItemDuplicatorTests
    {
        private const string Folder = "Assets/ItemDuplicatorTestAssets";

        [SetUp]
        public void SetUp()
        {
            // Half-built assets complain while they are being filled in.
            LogAssert.ignoreFailingMessages = true;
            AssetDatabase.CreateFolder("Assets", "ItemDuplicatorTestAssets");
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void ACopyGetsItsOwnPrefabAndGoesLastInTheCatalog()
        {
            PlaceableSO original = Create<PlaceableSO>("Chair");
            GameObject built = new GameObject("Chair");
            built.AddComponent<NetworkObject>();
            built.AddComponent<PlacedItem>();
            Set(built.GetComponent<PlacedItem>(), "item", original);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(built, Folder + "/Chair.prefab");
            Object.DestroyImmediate(built);

            SerializedObject item = new SerializedObject(original);
            item.FindProperty("displayName").stringValue = "Chair";
            item.FindProperty("price").intValue = 25;
            item.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<NetworkObject>();
            item.ApplyModifiedPropertiesWithoutUndo();
            BuildCatalogSO catalog = Create<BuildCatalogSO>("Catalog");
            SerializedObject listed = new SerializedObject(catalog);
            listed.FindProperty("items").arraySize = 1;
            listed.FindProperty("items").GetArrayElementAtIndex(0).objectReferenceValue = original;
            listed.ApplyModifiedPropertiesWithoutUndo();

            PlaceableSO copy = (PlaceableSO)ItemDuplicator.Duplicate(original, "Big chair", catalog, "items", "prefab");

            Assert.AreEqual("BigChair", copy.name);
            Assert.AreEqual("Big chair", copy.DisplayName);
            Assert.AreEqual(original.Price, copy.Price);
            Assert.AreEqual(2, catalog.Items.Count);
            Assert.AreSame(original, catalog.Items[0]);
            Assert.AreSame(copy, catalog.Items[1]);
            Assert.AreNotSame(original.Prefab, copy.Prefab);
            Assert.AreSame(copy, copy.Prefab.GetComponent<PlacedItem>().Item);
            Assert.AreSame(original, original.Prefab.GetComponent<PlacedItem>().Item);
        }

        [Test]
        public void ACopiedElementHasItsOwnIdAndPrefab()
        {
            GameObject built = new GameObject("Rock");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(built, Folder + "/Rock.prefab");
            Object.DestroyImmediate(built);
            AquascapeCatalogSO catalog = Create<AquascapeCatalogSO>("Decor");
            SerializedObject serialized = new SerializedObject(catalog);
            SerializedProperty pieces = serialized.FindProperty("pieces");
            pieces.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                SerializedProperty piece = pieces.GetArrayElementAtIndex(i);
                piece.FindPropertyRelative("id").stringValue = i == 0 ? "rock" : "bigrock";
                piece.FindPropertyRelative("displayName").stringValue = i == 0 ? "Rock" : "Big rock";
                piece.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            int added = ItemDuplicator.DuplicateElement(catalog, "pieces", 0, "Big rock");

            Assert.AreEqual(2, added);
            Assert.AreEqual("rock", catalog.Pieces[0].id);
            Assert.AreEqual("bigrock", catalog.Pieces[1].id);
            Assert.AreEqual("bigrock2", catalog.Pieces[2].id);
            Assert.AreEqual("Big rock", catalog.Pieces[2].displayName);
            Assert.AreNotSame(prefab, catalog.Pieces[2].prefab);
            Assert.AreSame(prefab, catalog.Pieces[0].prefab);
        }

        private static T Create<T>(string name) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, $"{Folder}/{name}.asset");
            return asset;
        }

        private static void Set(Object target, string field, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
