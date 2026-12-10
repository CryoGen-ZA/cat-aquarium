using System;
using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using CatQuarium.Player.Equipment;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Stock;
using CatQuarium.Shop.Upgrades;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Editor.Items
{
    /// <summary>
    /// A tab of the item editor: which catalog its items come from, and which of their fields are prices and models.
    /// </summary>
    public class ItemCategory
    {
        public string Title;
        /// Fields shown for editing right in the list, with what to call them.
        public (string field, string label)[] Prices = Array.Empty<(string, string)>();
        /// The field holding the item's prefab, or null if it has none.
        public string PrefabField;
        /// Whether its items can be copied to make new ones.
        public bool CanDuplicate;
        public Func<List<ItemEntry>> List;
        /// The catalog and the name of its list that new items are added to. Unused for elements of a list.
        public Func<(Object catalog, string list)> Catalog;

        /// Every tab, in the order shown.
        public static ItemCategory[] All()
        {
            return new[]
            {
                new ItemCategory
                {
                    Title = "Buildables",
                    Prices = new[] { ("price", "Price") },
                    PrefabField = "prefab",
                    CanDuplicate = true,
                    List = () => Assets<BuildCatalogSO>("BuildCatalog", "items"),
                    Catalog = () => (ContentAssets.Find<BuildCatalogSO>("BuildCatalog"), "items")
                },
                new ItemCategory
                {
                    Title = "Products",
                    Prices = new[] { ("defaultPrice", "Sells"), ("cratePrice", "Crate") },
                    PrefabField = "visual",
                    CanDuplicate = true,
                    List = () => Assets<ProductCatalogSO>("ProductCatalog", "products"),
                    Catalog = () => (ContentAssets.Find<ProductCatalogSO>("ProductCatalog"), "products")
                },
                new ItemCategory
                {
                    Title = "Fish",
                    Prices = new[] { ("defaultPrice", "Sells") },
                    CanDuplicate = true,
                    List = () => Assets<FishingSO>("Fishing", "fish"),
                    Catalog = () => (ContentAssets.Find<FishingSO>("Fishing"), "fish")
                },
                new ItemCategory
                {
                    Title = "Equipment",
                    PrefabField = "worldPrefab",
                    List = () => Assets<EquipmentCatalogSO>("EquipmentCatalog", "items")
                },
                new ItemCategory
                {
                    Title = "Upgrades",
                    Prices = new[] { ("price", "Price") },
                    List = Upgrades
                },
                new ItemCategory
                {
                    Title = "Tank decor",
                    PrefabField = "prefab",
                    CanDuplicate = true,
                    List = Decor
                }
            };
        }

        private static List<ItemEntry> Assets<T>(string catalog, string list) where T : ScriptableObject
        {
            List<ItemEntry> entries = new List<ItemEntry>();
            T asset = ContentAssets.Find<T>(catalog);
            if (asset == null) return entries;

            SerializedProperty items = new SerializedObject(asset).FindProperty(list);
            for (int i = 0; i < items.arraySize; i++)
            {
                Object item = items.GetArrayElementAtIndex(i).objectReferenceValue;
                if (item != null)
                {
                    entries.Add(new ItemEntry { Asset = item });
                }
            }

            return entries;
        }

        private static List<ItemEntry> Upgrades()
        {
            List<ItemEntry> entries = new List<ItemEntry>();
            UpgradeCatalogSO asset = ContentAssets.Find<UpgradeCatalogSO>("Upgrades");
            if (asset == null) return entries;

            for (int track = 0; track < asset.Tracks.Count; track++)
            {
                for (int tier = 0; tier < asset.Tracks[track].Tiers.Count; tier++)
                {
                    entries.Add(new ItemEntry
                    {
                        Asset = asset,
                        Element = $"tracks.Array.data[{track}].tiers.Array.data[{tier}]",
                        Group = asset.Tracks[track].Title
                    });
                }
            }

            return entries;
        }

        private static List<ItemEntry> Decor()
        {
            List<ItemEntry> entries = new List<ItemEntry>();
            AquascapeCatalogSO asset = ContentAssets.Find<AquascapeCatalogSO>("Aquascape");
            if (asset == null) return entries;

            SerializedObject serialized = new SerializedObject(asset);
            foreach ((string list, string group) in new[]
                { ("substrates", "Substrates"), ("pieces", "Rocks, wood and plants"), ("lights", "Lamps") })
            {
                for (int i = 0; i < serialized.FindProperty(list).arraySize; i++)
                {
                    entries.Add(new ItemEntry { Asset = asset, Element = $"{list}.Array.data[{i}]", Group = group });
                }
            }

            return entries;
        }
    }
}
