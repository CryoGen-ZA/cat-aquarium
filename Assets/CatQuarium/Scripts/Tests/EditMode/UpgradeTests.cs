using System.Collections.Generic;
using System.Linq;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Items;
using CatQuarium.Core.Save;
using CatQuarium.Shop.Stock;
using CatQuarium.Shop.Upgrades;
using CatQuarium.Editor;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class UpgradeTests
    {
        private UpgradeCatalogSO _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<UpgradeCatalogSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void TiersAreBoughtInOrderWithEnoughFins()
        {
            Assert.IsNull(UpgradeCatalogSO.Refusal(0, 1, 100, 100));
            Assert.AreEqual("Owned", UpgradeCatalogSO.Refusal(1, 1, 100, 100));
            Assert.AreEqual("Locked", UpgradeCatalogSO.Refusal(0, 2, 100, 100));
            Assert.AreEqual("Not enough Fins", UpgradeCatalogSO.Refusal(0, 1, 101, 100));
        }

        [Test]
        public void TheBucketGrowsWithEachTier()
        {
            Assert.AreEqual(5f, _catalog.Value(UpgradeKind.Bucket, 0, 5f));
            Assert.AreEqual(8f, _catalog.Value(UpgradeKind.Bucket, 1, 5f));
            Assert.AreEqual(10f, _catalog.Value(UpgradeKind.Bucket, 2, 5f));
            Assert.AreEqual(15f, _catalog.Value(UpgradeKind.Bucket, 3, 5f));
        }

        [Test]
        public void EveryKindHasTheTiersAskedFor()
        {
            int[] expected = { 3, 2, 3, 1, 2, 3, 3 };
            for (int i = 0; i < UpgradeCatalogSO.KindCount; i++)
            {
                Assert.AreEqual(expected[i], _catalog.Find((UpgradeKind)i).Tiers.Count, ((UpgradeKind)i).ToString());
            }
        }

        [Test]
        public void ThreeProductsAreSoldFromTheStartAndUpgradesUnlockTheRest()
        {
            ProductCatalogSO products = ContentAssets.Find<ProductCatalogSO>("ProductCatalog");
            int tiers = _catalog.Find(UpgradeKind.StockRange).Tiers.Count;

            CollectionAssert.AreEquivalent(new[] { "FishFood", "GravelBag", "Net" },
                products.Products.Where(product => product.UnlockLevel == 0).Select(product => product.name));
            foreach (ProductSO product in products.Products)
            {
                Assert.LessOrEqual(product.UnlockLevel, tiers, product.name);
            }
        }

        [Test]
        public void RarerFishNeedABetterRod()
        {
            FishingSO config = ContentAssets.Find<FishingSO>("Fishing");
            HashSet<FishRarity> reachable = new HashSet<FishRarity>();
            foreach (FishRarity best in new[] { FishRarity.Common, FishRarity.Rare, FishRarity.Legendary })
            {
                for (float roll = 0f; roll < 1f; roll += 0.01f)
                {
                    foreach (FishSO species in config.Fish)
                    {
                        FishSO picked = config.PickFish(species.Water, roll, best);
                        if (picked.HasRodLimit) continue;

                        Assert.LessOrEqual(picked.Rarity, best);
                        reachable.Add(picked.Rarity);
                    }
                }
            }

            Assert.AreEqual(4, reachable.Count, "Each rarity should be catchable somewhere.");
        }

        [Test]
        public void UpgradesAndAnOverFullBucketSurviveReturning()
        {
            FishBucketStore store = new GameObject("Store").AddComponent<FishBucketStore>();
            int[] levels = new int[UpgradeCatalogSO.KindCount];
            levels[(int)UpgradeKind.Bucket] = 2;
            store.Keep("tom", new List<FishCatch> { default, default, default }, levels);

            Inventory<FishCatch> bucket = store.For(1, 2);
            store.Identify(1, "tom");

            Assert.AreEqual(3, bucket.Count);
            Assert.IsTrue(bucket.IsFull);
            Assert.AreEqual(2, store.LevelsFor(1)[(int)UpgradeKind.Bucket]);

            store.Remove(1);
            store.For(2, 5);
            store.Identify(2, "tom");
            Assert.AreEqual(2, store.LevelsFor(2)[(int)UpgradeKind.Bucket]);
            Object.DestroyImmediate(store.gameObject);
        }

        [Test]
        public void ASaveFromBeforeUpgradesHasNone()
        {
            SaveData data = JsonUtility.FromJson<SaveData>("{\"version\":2,\"fins\":100,\"buckets\":[{\"player\":\"tom\"}]}");
            data.Upgrade();

            Assert.AreEqual(SaveData.CurrentVersion, data.version);
            Assert.AreEqual(100, data.fins);
            Assert.IsEmpty(data.upgrades);
            Assert.IsEmpty(data.buckets[0].upgrades);
        }
    }
}
