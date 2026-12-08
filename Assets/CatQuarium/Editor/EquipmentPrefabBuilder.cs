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

        /// Shared with the mop seen in a player's paws.
        internal static readonly Color MopHandleColour = new Color(0.25f, 0.45f, 0.8f);
        internal static readonly Color MopHeadColour = new Color(0.85f, 0.85f, 0.8f);

        /// Shared with the rod seen in a player's paws.
        internal static readonly Color RodColour = new Color(0.35f, 0.2f, 0.1f);

        internal static EquipmentCatalogSO Build(out EquipmentSO rod, out EquipmentSO mop)
        {
            EnsureFolder(Folder);
            rod = LoadOrCreateEquipment("FishingRod", "Fishing rod");
            Set(rod, "worldPrefab", CreateRodPickup(rod));
            mop = LoadOrCreateEquipment("Mop", "Mop");
            Set(mop, "worldPrefab", CreateMopPickup(mop));

            EquipmentCatalogSO catalog = LoadOrCreate<EquipmentCatalogSO>(Folder + "/EquipmentCatalog.asset");
            List<Object> items = new List<Object>();
            foreach (EquipmentSO item in catalog.Items)
            {
                items.Add(item);
            }

            // Appended, so that what is already listed keeps its place.
            foreach (EquipmentSO item in new[] { rod, mop })
            {
                if (!items.Contains(item))
                {
                    items.Add(item);
                }
            }

            SetArray(catalog, "items", items);
            return catalog;
        }

        private static EquipmentSO LoadOrCreateEquipment(string fileName, string displayName)
        {
            string path = $"{Folder}/{fileName}.asset";
            EquipmentSO equipment = AssetDatabase.LoadAssetAtPath<EquipmentSO>(path);
            if (equipment != null) return equipment;

            equipment = ScriptableObject.CreateInstance<EquipmentSO>();
            SerializedObject serialized = new SerializedObject(equipment);
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(equipment, path);
            return equipment;
        }

        // Lies along X like the rod, with the head at the end that is lowest when racked.
        private static NetworkObject CreateMopPickup(EquipmentSO mop)
        {
            Material handle = CreateLitMaterial("MopHandle", MopHandleColour);
            Material head = CreateLitMaterial("MopHead", MopHeadColour);
            GameObject root = new GameObject("MopPickup");
            root.AddComponent<NetworkObject>();
            BoxCollider body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, 0.06f, 0f);
            body.size = new Vector3(RodLength, 0.12f, 0.24f);

            Transform pole = CreateProp("Pole", PrimitiveType.Cylinder, root.transform, handle);
            pole.localPosition = new Vector3(0f, 0.06f, 0f);
            pole.localEulerAngles = new Vector3(0f, 0f, 90f);
            pole.localScale = new Vector3(0.035f, RodLength * 0.5f, 0.035f);
            CreateBox("Head", root.transform, head, new Vector3(-RodLength * 0.46f, 0.06f, 0f),
                new Vector3(0.1f, 0.1f, 0.24f));

            Set(root.AddComponent<EquipmentPickup>(), "item", mop);
            return SaveNetworkPrefab(root, $"{Root}/Generated/{root.name}.prefab");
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
