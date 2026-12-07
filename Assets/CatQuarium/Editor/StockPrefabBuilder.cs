using System.Collections.Generic;
using CatQuarium.Stock;
using FishNet.Object;
using CatQuarium.UI;
using UnityEditor;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Creates the products, their placeholder visuals, the crate prefab and the product catalog.
    internal static class StockPrefabBuilder
    {
        private const string Folder = Root + "/Config/Products";
        private const string PrefabFolder = Root + "/Generated";
        private const float LabelPixelsPerMetre = 400f;

        /// One piece of a placeholder item.
        private struct Part
        {
            public PrimitiveType Shape;
            public Vector3 Position;
            public Vector3 Scale;
            public Vector3 Rotation;
            public Color? Colour;

            public Part(PrimitiveType shape, Vector3 position, Vector3 scale, Color? colour = null,
                Vector3 rotation = default)
            {
                Shape = shape;
                Position = position;
                Scale = scale;
                Colour = colour;
                Rotation = rotation;
            }
        }

        internal static ProductCatalogSO Build()
        {
            EnsureFolder(Folder);
            Color dark = new Color(0.15f, 0.15f, 0.17f);
            Color wood = new Color(0.45f, 0.3f, 0.18f);

            List<Object> products = new List<Object>
            {
                Product("FishFood", "Fish food", 12, 8, new Color(0.95f, 0.45f, 0.15f),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(0.14f, 0.09f, 0.14f)),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.19f, 0f), new Vector3(0.15f, 0.012f, 0.15f),
                        dark)),
                Product("WaterConditioner", "Water conditioner", 12, 8, new Color(0.2f, 0.5f, 0.95f),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.1f, 0.1f)),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.225f, 0f), new Vector3(0.05f, 0.025f, 0.05f),
                        Color.white)),
                Product("Filter", "Filter", 6, 4, new Color(0.3f, 0.32f, 0.36f),
                    new Part(PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(0.17f, 0.22f, 0.12f)),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.245f, 0f), new Vector3(0.05f, 0.03f, 0.05f),
                        dark)),
                Product("Net", "Net", 8, 6, new Color(0.2f, 0.75f, 0.4f),
                    new Part(PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0f), new Vector3(0.18f, 0.14f, 0.04f)),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0f), new Vector3(0.025f, 0.07f, 0.025f),
                        dark)),
                Product("GravelBag", "Gravel bag", 6, 4, new Color(0.8f, 0.68f, 0.45f),
                    new Part(PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.19f, 0.16f, 0.15f)),
                    new Part(PrimitiveType.Cube, new Vector3(0f, 0.175f, 0f), new Vector3(0.12f, 0.03f, 0.05f), wood)),
                Product("Plant", "Plant", 8, 4, new Color(0.2f, 0.6f, 0.2f),
                    new Part(PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.12f, 0.04f, 0.12f),
                        wood),
                    new Part(PrimitiveType.Sphere, new Vector3(0f, 0.17f, 0f), new Vector3(0.16f, 0.2f, 0.16f))),
                Product("Rock", "Rock", 8, 4, new Color(0.5f, 0.5f, 0.52f),
                    new Part(PrimitiveType.Sphere, new Vector3(0f, 0.065f, 0f), new Vector3(0.19f, 0.13f, 0.16f)),
                    new Part(PrimitiveType.Sphere, new Vector3(0.04f, 0.12f, 0f), new Vector3(0.1f, 0.09f, 0.1f))),
                Product("Driftwood", "Driftwood", 6, 3, new Color(0.4f, 0.27f, 0.15f),
                    new Part(PrimitiveType.Capsule, new Vector3(0f, 0.04f, 0f), new Vector3(0.07f, 0.1f, 0.07f),
                        null, new Vector3(0f, 0f, 90f)),
                    new Part(PrimitiveType.Capsule, new Vector3(0.03f, 0.1f, 0f), new Vector3(0.04f, 0.07f, 0.04f),
                        null, new Vector3(0f, 0f, 40f)))
            };

            ProductCatalogSO catalog = LoadOrCreate<ProductCatalogSO>(Folder + "/ProductCatalog.asset");
            if (catalog.Products.Count == 0)
            {
                SetArray(catalog, "products", products);
            }

            Set(catalog, "cratePrefab", CreateCratePrefab(catalog));
            return catalog;
        }

        private static ProductSO Product(string fileName, string displayName, int perCrate, int perSpot,
            Color colour, params Part[] parts)
        {
            string path = $"{Folder}/{fileName}.asset";
            ProductSO product = AssetDatabase.LoadAssetAtPath<ProductSO>(path);
            if (product == null)
            {
                product = ScriptableObject.CreateInstance<ProductSO>();
                SerializedObject serialized = new SerializedObject(product);
                serialized.FindProperty("displayName").stringValue = displayName;
                serialized.FindProperty("perCrate").intValue = perCrate;
                serialized.FindProperty("perSpot").intValue = perSpot;
                serialized.FindProperty("colour").colorValue = colour;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(product, path);
            }

            GameObject placeholder = CreateVisual(fileName, product.Colour, parts);
            // Real art assigned by hand is left alone.
            if (product.Visual == null)
            {
                Set(product, "visual", placeholder);
            }

            return product;
        }

        private static GameObject CreateVisual(string name, Color colour, Part[] parts)
        {
            GameObject root = new GameObject($"Product{name}");
            for (int i = 0; i < parts.Length; i++)
            {
                Material material = CreateLitMaterial($"{name}{i}", parts[i].Colour ?? colour);
                Transform piece = CreateProp("Part", parts[i].Shape, root.transform, material);
                piece.localPosition = parts[i].Position;
                piece.localEulerAngles = parts[i].Rotation;
                piece.localScale = parts[i].Scale;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static NetworkObject CreateCratePrefab(ProductCatalogSO catalog)
        {
            Vector3 size = catalog.CrateSize;
            Material wood = CreateLitMaterial("Crate", new Color(0.62f, 0.47f, 0.28f));
            Material tint = CreateLitMaterial("CrateBand", Color.white);
            GameObject root = new GameObject("StockCrate");
            root.AddComponent<NetworkObject>();
            BoxCollider body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, size.y * 0.5f, 0f);
            body.size = size;

            CreateBox("Box", root.transform, wood, body.center, size);
            Transform band = CreateBox("Band", root.transform, tint, new Vector3(0f, size.y * 0.15f, 0f),
                new Vector3(size.x + 0.01f, size.y * 0.18f, size.z + 0.01f));

            // On the top and both long sides, so it reads however the crate is turned.
            List<Object> labels = new List<Object>
            {
                CreateLabel(root.transform, new Vector3(0f, size.y + 0.002f, 0f), Quaternion.Euler(90f, 0f, 0f),
                    new Vector2(size.x, size.z)),
                CreateLabel(root.transform, new Vector3(0f, size.y * 0.62f, size.z * 0.5f + 0.002f),
                    Quaternion.Euler(0f, 180f, 0f), new Vector2(size.x, size.y * 0.7f)),
                CreateLabel(root.transform, new Vector3(0f, size.y * 0.62f, -size.z * 0.5f - 0.002f),
                    Quaternion.identity, new Vector2(size.x, size.y * 0.7f))
            };

            StockCrate crate = root.AddComponent<StockCrate>();
            Set(crate, "catalog", catalog);
            Set(crate, "body", body);
            Set(crate, "band", band.GetComponent<Renderer>());
            SetArray(crate, "labels", labels);
            return SaveNetworkPrefab(root, $"{PrefabFolder}/{root.name}.prefab");
        }

        private static DocumentLabel CreateLabel(Transform parent, Vector3 position, Quaternion rotation, Vector2 size)
        {
            return CreateWorldText("CrateLabel", parent, position, rotation, size, LabelPixelsPerMetre);
        }
    }
}
