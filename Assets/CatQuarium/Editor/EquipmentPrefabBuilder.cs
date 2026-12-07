using System.Collections.Generic;
using CatQuarium.Equipment;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Creates the equipment assets and the prefabs of equipment lying in the world.
    internal static class EquipmentPrefabBuilder
    {
        private const string Folder = Root + "/Config/Equipment";
        private const float RodLength = 1.1f;

        /// Shared with the rod seen in a player's paws.
        internal static readonly Color RodColour = new Color(0.35f, 0.2f, 0.1f);

        internal static EquipmentCatalogSO Build(out EquipmentSO rod)
        {
            EnsureFolder(Folder);
            string path = Folder + "/FishingRod.asset";
            rod = AssetDatabase.LoadAssetAtPath<EquipmentSO>(path);
            if (rod == null)
            {
                rod = ScriptableObject.CreateInstance<EquipmentSO>();
                SerializedObject serialized = new SerializedObject(rod);
                serialized.FindProperty("displayName").stringValue = "Fishing rod";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(rod, path);
            }

            Set(rod, "worldPrefab", CreateRodPickup(rod));

            EquipmentCatalogSO catalog = LoadOrCreate<EquipmentCatalogSO>(Folder + "/EquipmentCatalog.asset");
            if (catalog.Items.Count == 0)
            {
                SetArray(catalog, "items", new List<Object> { rod });
            }

            return catalog;
        }

        // Lies along X, resting on its pivot.
        private static NetworkObject CreateRodPickup(EquipmentSO rod)
        {
            Material wood = CreateLitMaterial("RodPickup", RodColour);
            Material grip = CreateLitMaterial("RodGrip", new Color(0.8f, 0.65f, 0.35f));
            Material reel = CreateLitMaterial("RodReel", new Color(0.7f, 0.72f, 0.75f));
            GameObject root = new GameObject("FishingRodPickup");
            root.AddComponent<NetworkObject>();
            BoxCollider body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.05f, 0f);
            body.size = new Vector3(RodLength, 0.1f, 0.16f);

            Transform pole = CreateProp("Pole", PrimitiveType.Cylinder, root.transform, wood);
            pole.localPosition = new Vector3(0f, 0.05f, 0f);
            pole.localEulerAngles = new Vector3(0f, 0f, 90f);
            pole.localScale = new Vector3(0.03f, RodLength * 0.5f, 0.03f);
            CreateBox("Grip", root.transform, grip, new Vector3(-RodLength * 0.4f, 0.05f, 0f),
                new Vector3(0.2f, 0.055f, 0.055f));
            Transform spool = CreateProp("Reel", PrimitiveType.Cylinder, root.transform, reel);
            spool.localPosition = new Vector3(-RodLength * 0.24f, 0.05f, 0.05f);
            spool.localEulerAngles = new Vector3(90f, 0f, 0f);
            spool.localScale = new Vector3(0.09f, 0.025f, 0.09f);

            Set(root.AddComponent<EquipmentPickup>(), "item", rod);
            return SaveNetworkPrefab(root, $"{Root}/Generated/{root.name}.prefab");
        }
    }
}
