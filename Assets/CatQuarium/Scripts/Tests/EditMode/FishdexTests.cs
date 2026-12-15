using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Save;
using CatQuarium.Editor;
using CatQuarium.Shop.Upgrades;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishdexTests
    {
        private static FishSO Species(int index)
        {
            return ContentAssets.Find<FishingSO>("Fishing").Fish[index];
        }

        [Test]
        public void CatchesAreCountedAndTheBestAndRarestRemembered()
        {
            Fishdex dex = new Fishdex();
            dex.Record(new FishCatch(Species(0), 0.5f));
            dex.Record(new FishCatch(Species(0), 0.2f, true));
            dex.Record(new FishCatch(Species(0), 0.1f));

            FishdexEntry entry = dex.Entries[Species(0)];
            Assert.AreEqual(1, dex.Entries.Count);
            Assert.AreEqual(3, entry.Caught);
            Assert.AreEqual(2.2f, entry.Best, 0.001f);
            Assert.IsTrue(entry.Rare);
        }

        [Test]
        public void UnlockingKeepsARealRecordAndRemovingForgetsIt()
        {
            Fishdex dex = new Fishdex();
            dex.Record(new FishCatch(Species(0), 0.5f));
            dex.Unlock(Species(0));
            dex.Unlock(Species(1));

            Assert.AreEqual(1.5f, dex.Entries[Species(0)].Best, 0.001f);
            Assert.AreEqual(1, dex.Entries[Species(0)].Caught);
            Assert.AreEqual(1f, dex.Entries[Species(1)].Best, 0.001f);

            dex.Remove(Species(0));
            Assert.IsFalse(dex.Entries.ContainsKey(Species(0)));
        }

        [Test]
        public void ItSurvivesLeavingAndReturning()
        {
            FishBucketStore store = new GameObject("Store").AddComponent<FishBucketStore>();
            Fishdex kept = new Fishdex();
            kept.Record(new FishCatch(Species(1)));
            store.Keep("tom", new List<FishCatch>(), null, kept);

            store.For(1, 5);
            store.Identify(1, "tom");
            Assert.AreEqual(1, store.DexFor(1).Entries[Species(1)].Caught);

            store.Remove(1);
            store.For(2, 5);
            store.Identify(2, "tom");
            Assert.AreEqual(1, store.DexFor(2).Entries[Species(1)].Caught);
            Object.DestroyImmediate(store.gameObject);
        }

        [Test]
        public void ASaveKeepsItAndOneFromBeforeHasNone()
        {
            SaveData data = new SaveData();
            data.buckets.Add(new SavedBucket
            {
                player = "tom",
                fishdex = new List<SavedDexEntry> { new SavedDexEntry { species = "Guppy", caught = 2, best = 1.5f } }
            });

            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            Assert.AreEqual(2, read.buckets[0].fishdex[0].caught);

            SaveData old = JsonUtility.FromJson<SaveData>("{\"buckets\":[{\"player\":\"tom\"}]}");
            Assert.IsEmpty(old.buckets[0].fishdex);
        }

        [Test]
        public void TheRodNeededIsNamedAfterItsUpgrade()
        {
            UpgradeCatalogSO catalog = ScriptableObject.CreateInstance<UpgradeCatalogSO>();
            var tiers = catalog.Find(UpgradeKind.FishingRod).Tiers;

            Assert.AreEqual("Any rod", Fishdex.RodNeeded(FishRarity.Common, -1, tiers));
            Assert.AreEqual("Enhanced Fishing Rod II or better", Fishdex.RodNeeded(FishRarity.Epic, -1, tiers));
            Assert.AreEqual("The basic rod only", Fishdex.RodNeeded(FishRarity.Rare, 0, tiers));
            Assert.AreEqual("No better than Enhanced Fishing Rod I", Fishdex.RodNeeded(FishRarity.Common, 1, tiers));
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void EveryFishIsDescribed()
        {
            foreach (FishSO species in ContentAssets.Find<FishingSO>("Fishing").Fish)
            {
                Assert.IsNotEmpty(species.Description, species.name);
            }
        }
    }
}
