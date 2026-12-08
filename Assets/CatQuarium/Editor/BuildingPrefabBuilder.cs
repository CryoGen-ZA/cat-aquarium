using System.Collections.Generic;
using CatQuarium.Building;
using CatQuarium.Checkout;
using CatQuarium.Fishing;
using CatQuarium.Stock;
using CatQuarium.Tanks;
using CatQuarium.UI;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Creates the build catalog and the networked prefab of everything in it.
    internal static class BuildingPrefabBuilder
    {
        private const string Folder = Root + "/Config/Building";
        private const string PrefabFolder = Root + "/Generated";
        private const float BoardThickness = 0.06f;
        private const float PostThickness = 0.08f;
        private const float LowerBoardTop = 0.3f;
        private const float UpperBoardTop = 1f;
        private const float TagThickness = 0.01f;
        private const float TagPixelsPerMetre = 400f;
        private const int TankTagLines = 4;
        private const float TankTagHeight = 0.045f;
        private const float GravelTop = 0.04f;

        internal static BuildCatalogSO Build(FishingSO fishing, ProductCatalogSO products)
        {
            EnsureFolder(Folder);
            PlaceableSO shelf = LoadOrCreatePlaceable<PlaceableSO>("TankShelf", "Tank shelf",
                new Vector3(2.6f, 1.6f, 0.7f), PlaceableCategory.Shelves, 100, null);
            TankSO[] tanks =
            {
                LoadOrCreateTank("SmallTank", "Small tank", new Vector3(0.55f, 0.35f, 0.4f), 6, 50),
                LoadOrCreateTank("MediumTank", "Medium tank", new Vector3(0.8f, 0.45f, 0.45f), 14, 100),
                LoadOrCreateTank("LargeTank", "Large tank", new Vector3(1.1f, 0.55f, 0.55f), 30, 200)
            };

            Set(shelf, "prefab", CreateShelfPrefab(shelf));

            PlaceableSO productShelf = LoadOrCreatePlaceable<PlaceableSO>("ProductShelf", "Product shelf",
                new Vector3(2f, 1.7f, 0.55f), PlaceableCategory.Shelves, 120, null);
            Set(productShelf, "prefab", CreateProductShelfPrefab(productShelf, products));
            PlaceableSO register = LoadOrCreatePlaceable<PlaceableSO>("CashRegister", "Cash register",
                new Vector3(1.8f, 1.3f, 0.7f), PlaceableCategory.Counters, 150, null);
            BuildCatalogSO catalog = LoadOrCreate<BuildCatalogSO>(Folder + "/BuildCatalog.asset");
            Set(register, "prefab", CreateRegisterPrefab(register, catalog));

            Material water = CreateTransparentMaterial("TankWater", new Color(0.5f, 0.8f, 0.95f, 0.25f), 0.95f);
            Material gravel = CreateLitMaterial("Gravel", new Color(0.6f, 0.52f, 0.4f));
            Material rim = CreateLitMaterial("TankRim", new Color(0.1f, 0.1f, 0.12f));
            Material scales = CreateLitMaterial("TankFish", Color.white);
            foreach (TankSO tank in tanks)
            {
                Set(tank, "prefab", CreateTankPrefab(tank, fishing, catalog, water, gravel, rim, scales));
            }

            AddMissing(catalog, shelf, tanks[0], tanks[1], tanks[2], productShelf, register);
            Set(catalog, "fishing", fishing);
            return catalog;
        }

        // Appends, so an order or extra items set up by hand survive rebuilding.
        private static void AddMissing(BuildCatalogSO catalog, params PlaceableSO[] wanted)
        {
            List<Object> items = new List<Object>(catalog.Items);
            foreach (PlaceableSO item in wanted)
            {
                if (!items.Contains(item))
                {
                    items.Add(item);
                }
            }

            SetArray(catalog, "items", items);
        }

        private static T LoadOrCreatePlaceable<T>(string fileName, string displayName, Vector3 size,
            PlaceableCategory category, int price, System.Action<SerializedObject> extra) where T : PlaceableSO
        {
            string path = $"{Folder}/{fileName}.asset";
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            T placeable = ScriptableObject.CreateInstance<T>();
            SerializedObject serialized = new SerializedObject(placeable);
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("size").vector3Value = size;
            serialized.FindProperty("price").intValue = price;
            serialized.FindProperty("category").enumValueIndex = (int)category;
            extra?.Invoke(serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(placeable, path);
            return placeable;
        }

        private static TankSO LoadOrCreateTank(string fileName, string displayName, Vector3 size, int space,
            int price)
        {
            return LoadOrCreatePlaceable<TankSO>(fileName, displayName, size, PlaceableCategory.Tanks, price, serialized =>
            {
                serialized.FindProperty("space").intValue = space;
            });
        }

        private static NetworkObject SavePlaceable(GameObject root, PlaceableSO item)
        {
            Set(root.AddComponent<PlacedItem>(), "item", item);
            if (!item.GoesInShelfSlot)
            {
                // Cuts the item out of the NavMesh, so townsfolk walk around it.
                NavMeshObstacle obstacle = root.AddComponent<NavMeshObstacle>();
                obstacle.center = new Vector3(0f, item.Size.y * 0.5f, 0f);
                obstacle.size = item.Size;
                obstacle.carving = true;
            }

            return SaveNetworkPrefab(root, $"{PrefabFolder}/{root.name}.prefab");
        }

        private static NetworkObject CreateShelfPrefab(PlaceableSO shelf)
        {
            Material wood = CreateLitMaterial("ShelfWood", new Color(0.55f, 0.38f, 0.22f));
            GameObject root = new GameObject("TankShelf");
            root.AddComponent<NetworkObject>();
            TankShelf tankShelf = root.AddComponent<TankShelf>();
            // A trigger smaller than every tank, so a placed tank is always hit before its slot.
            SetArray(tankShelf, "slots", CreateShelving(tankShelf, shelf.Size, wood,
                new[] { LowerBoardTop, UpperBoardTop }, new Vector3(0.45f, 0.2f, 0.35f)));
            return SavePlaceable(root, shelf);
        }

        private static NetworkObject CreateProductShelfPrefab(PlaceableSO shelf, ProductCatalogSO products)
        {
            Material metal = CreateLitMaterial("ProductShelf", new Color(0.75f, 0.76f, 0.78f));
            GameObject root = new GameObject("ProductShelf");
            root.AddComponent<NetworkObject>();
            ProductShelf productShelf = root.AddComponent<ProductShelf>();
            Set(productShelf, "catalog", products);
            List<Object> spots = CreateShelving(productShelf, shelf.Size, metal, new[] { 0.25f, 0.75f, 1.25f },
                new Vector3(0.9f, 0.34f, 0.5f));
            SetArray(productShelf, "spots", spots);
            foreach (ShelfSlot slot in spots)
            {
                PriceSpot price = slot.gameObject.AddComponent<PriceSpot>();
                Set(price, "slot", slot);
                Set(price, "catalog", products);
            }

            List<Object> tags = new List<Object>();
            foreach (ShelfSlot slot in spots)
            {
                // On the edge of the board the spot stands on.
                Vector3 edge = slot.transform.localPosition + Vector3.down * (BoardThickness * 0.5f);
                AddPriceTags(tags, root.transform, edge, shelf.Size.z * 0.5f, new Vector2(0.6f, 0.08f));
            }

            ShelfPriceTags shelfTags = root.AddComponent<ShelfPriceTags>();
            Set(shelfTags, "shelf", productShelf);
            Set(shelfTags, "catalog", products);
            SetArray(shelfTags, "tags", tags);

            return SavePlaceable(root, shelf);
        }

        // One tag facing each way, so it reads whichever way round the item is put down.
        private static void AddPriceTags(List<Object> tags, Transform parent, Vector3 middle, float halfDepth,
            Vector2 size)
        {
            Material card = CreateLitMaterial("PriceTag", new Color(0.08f, 0.09f, 0.12f));
            for (int side = 1; side >= -1; side -= 2)
            {
                Vector3 facing = Vector3.forward * side;
                Transform root = new GameObject("PriceTag").transform;
                root.SetParent(parent, false);
                root.localPosition = middle + facing * (halfDepth + TagThickness * 0.5f);
                CreateBox("Card", root, card, Vector3.zero, new Vector3(size.x, size.y, TagThickness));

                // Text is readable from its negative Z side.
                DocumentLabel label = CreateWorldText("Sign", root, facing * (TagThickness * 0.5f + 0.002f),
                    Quaternion.LookRotation(-facing), size, TagPixelsPerMetre);
                PriceTag priceTag = root.gameObject.AddComponent<PriceTag>();
                Set(priceTag, "label", label);
                root.gameObject.SetActive(false);
                tags.Add(priceTag);
            }
        }

        // Four posts and a board per level, each board with a left and a right slot.
        private static List<Object> CreateShelving(NetworkBehaviour shelf, Vector3 size, Material material,
            float[] boardTops, Vector3 slotSize)
        {
            Transform root = shelf.transform;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    CreateSolid("Post", root, material,
                        new Vector3(x * (size.x - PostThickness) * 0.5f, size.y * 0.5f,
                            z * (size.z - PostThickness) * 0.5f),
                        new Vector3(PostThickness, size.y, PostThickness));
                }
            }

            List<Object> slots = new List<Object>();
            foreach (float top in boardTops)
            {
                CreateSolid("Board", root, material, new Vector3(0f, top - BoardThickness * 0.5f, 0f),
                    new Vector3(size.x, BoardThickness, size.z));
                for (int side = -1; side <= 1; side += 2)
                {
                    slots.Add(CreateSlot(shelf, slots.Count, new Vector3(side * size.x * 0.23f, top, 0f), slotSize));
                }
            }

            return slots;
        }

        private static ShelfSlot CreateSlot(NetworkBehaviour shelf, int index, Vector3 position, Vector3 size)
        {
            GameObject slotObject = new GameObject($"Slot{index + 1}");
            slotObject.transform.SetParent(shelf.transform, false);
            slotObject.transform.localPosition = position;
            BoxCollider trigger = slotObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, size.y * 0.5f, 0f);
            trigger.size = size;

            ShelfSlot slot = slotObject.AddComponent<ShelfSlot>();
            Set(slot, "shelf", shelf);
            Set(slot, "index", index);
            return slot;
        }

        private static NetworkObject CreateRegisterPrefab(PlaceableSO register,
            BuildCatalogSO catalog)
        {
            Vector3 size = register.Size;
            Material counter = CreateLitMaterial("Counter", new Color(0.45f, 0.28f, 0.18f));
            Material top = CreateLitMaterial("CounterTop", new Color(0.85f, 0.82f, 0.75f));
            Material till = CreateLitMaterial("Till", new Color(0.75f, 0.2f, 0.2f));
            Material dark = CreateLitMaterial("TillKeys", new Color(0.12f, 0.12f, 0.14f));
            GameObject root = new GameObject("CashRegister");
            root.AddComponent<NetworkObject>();
            Till component = root.AddComponent<Till>();
            Transform parent = root.transform;

            CreateSolid("Counter", parent, counter, new Vector3(0f, 0.43f, 0f),
                new Vector3(size.x - 0.1f, 0.86f, size.z - 0.1f));
            CreateSolid("Top", parent, top, new Vector3(0f, 0.89f, 0f), new Vector3(size.x, 0.06f, size.z));
            CreateSolid("Register", parent, till, new Vector3(0.4f, 1.02f, 0f), new Vector3(0.45f, 0.2f, 0.4f));
            CreateBox("Keys", parent, dark, new Vector3(0.4f, 1.13f, -0.06f), new Vector3(0.36f, 0.03f, 0.22f));
            CreateBox("Display", parent, dark, new Vector3(0.4f, 1.22f, 0.13f), new Vector3(0.3f, 0.14f, 0.05f));
            // On the cashier's side. Text is readable from its negative Z side.
            Set(component, "display", CreateWorldText("TillDisplay", parent, new Vector3(0.4f, 1.22f, 0.103f),
                Quaternion.identity, new Vector2(0.28f, 0.12f), 400f));
            Set(component, "building", catalog);
            return SavePlaceable(root, register);
        }

        private static NetworkObject CreateTankPrefab(TankSO tank, FishingSO fishing, BuildCatalogSO catalog,
            Material water, Material gravel, Material rim, Material scales)
        {
            Vector3 size = tank.Size;
            GameObject root = new GameObject(tank.name);
            root.AddComponent<NetworkObject>();
            BoxCollider body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, size.y * 0.5f, 0f);
            body.size = size;

            CreateBox("Gravel", root.transform, gravel, new Vector3(0f, 0.02f, 0f),
                new Vector3(size.x - 0.02f, 0.04f, size.z - 0.02f));
            Transform fill = CreateBox("Water", root.transform, water, new Vector3(0f, size.y * 0.5f, 0f),
                size * 0.98f);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox("Rim", root.transform, rim, new Vector3(0f, size.y, side * size.z * 0.5f),
                    new Vector3(size.x, 0.025f, 0.025f));
                CreateBox("Rim", root.transform, rim, new Vector3(side * size.x * 0.5f, size.y, 0f),
                    new Vector3(0.025f, 0.025f, size.z));
            }

            Transform template = new GameObject("FishTemplate").transform;
            template.SetParent(root.transform, false);
            Transform torso = CreateProp("Body", PrimitiveType.Sphere, template, scales);
            torso.localScale = new Vector3(1f, 0.45f, 0.3f);
            CreateBox("Tail", template, scales, new Vector3(-0.55f, 0f, 0f), new Vector3(0.22f, 0.35f, 0.05f));

            // Off in the prefab, so only copies made for real fish are ever seen.
            template.gameObject.SetActive(false);

            root.AddComponent<ShelfItem>();
            FishTank fishTank = root.AddComponent<FishTank>();
            Set(fishTank, "tank", tank);
            Set(fishTank, "fishing", fishing);
            Set(fishTank, "catalog", catalog);
            Set(fishTank, "care", LoadOrCreate<TankCareSO>(Root + "/Config/TankCare.asset"));
            TankFishView view = root.AddComponent<TankFishView>();
            Set(view, "tank", fishTank);
            Set(view, "template", template);
            Set(view, "water", fill.GetComponent<Renderer>());

            List<Object> tags = new List<Object>();
            for (int line = 0; line < TankTagLines; line++)
            {
                AddPriceTags(tags, root.transform,
                    new Vector3(0f, GravelTop + (line + 0.5f) * TankTagHeight, 0f), size.z * 0.5f,
                    new Vector2(0.42f, TankTagHeight));
            }

            TankPriceTags tankTags = root.AddComponent<TankPriceTags>();
            Set(tankTags, "tank", fishTank);
            SetArray(tankTags, "tags", tags);
            return SavePlaceable(root, tank);
        }
    }
}
