using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Save;
using CatQuarium.Environment.Npc;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishRequestTests
    {
        private readonly List<FishSO> _made = new List<FishSO>();

        [TearDown]
        public void TearDown()
        {
            foreach (FishSO fish in _made)
            {
                Object.DestroyImmediate(fish);
            }

            _made.Clear();
        }

        private FishSO Fish(string name, FishRarity rarity, int maxRod = -1)
        {
            FishSO fish = ScriptableObject.CreateInstance<FishSO>();
            fish.name = name;
            SerializedObject so = new SerializedObject(fish);
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("rarity").enumValueIndex = (int)rarity;
            so.FindProperty("maxRodLevel").intValue = maxRod;
            so.ApplyModifiedPropertiesWithoutUndo();
            _made.Add(fish);
            return fish;
        }

        [Test]
        public void OnlyAFishWithARodLimitIsAsked()
        {
            FishSO[] all = { Fish("Guppy", FishRarity.Common), Fish("Barb", FishRarity.Rare), Fish("Loach", FishRarity.Rare, 0) };

            for (float roll = 0f; roll <= 1f; roll += 0.25f)
            {
                Assert.AreEqual("Loach", FishRequestRules.Pick(all, 0, roll).name);
            }
        }

        [Test]
        public void NothingIsAskedForIfTheWeakestRodIsTooGoodForIt()
        {
            FishSO[] all = { Fish("Loach", FishRarity.Rare, 0), Fish("Guppy", FishRarity.Common) };

            Assert.IsNull(FishRequestRules.Pick(all, 1, 0.5f));
            Assert.IsNull(FishRequestRules.Pick(new FishSO[0], 0, 0.5f));
        }

        [Test]
        public void TheRollChoosesBetweenLimitedFish()
        {
            FishSO[] all = { Fish("A", FishRarity.Rare, 0), Fish("B", FishRarity.Rare, 1), Fish("C", FishRarity.Rare, 0) };

            Assert.AreEqual("A", FishRequestRules.Pick(all, 0, 0f).name);
            Assert.AreEqual("C", FishRequestRules.Pick(all, 0, 0.9f).name);
            Assert.AreEqual("B", FishRequestRules.Pick(all, 1, 0f).name, "a rod limit of 1 still suits a level 1 rod");
        }

        [Test]
        public void ALimitedFishBitesOnlyForTheStarterRod()
        {
            FishSO loach = Fish("Loach", FishRarity.Rare, 0);
            FishSO guppy = Fish("Guppy", FishRarity.Common);
            LogAssert.ignoreFailingMessages = true;
            FishingSO config = ScriptableObject.CreateInstance<FishingSO>();
            SerializedObject so = new SerializedObject(config);
            SerializedProperty list = so.FindProperty("fish");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = loach;
            list.GetArrayElementAtIndex(1).objectReferenceValue = guppy;
            so.ApplyModifiedPropertiesWithoutUndo();
            try
            {
                var water = loach.Water;
                Assert.AreEqual("Loach", config.PickFish(water, 0f, FishRarity.Common, 0).name, "the starter rod can");
                Assert.AreEqual("Guppy", config.PickFish(water, 0f, FishRarity.Rare, 1).name, "a better rod cannot");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ARequestLastsUntilTheEndOfItsDueDay()
        {
            int due = FishRequestRules.DueDay(3, 2);

            Assert.AreEqual(5, due);
            Assert.IsTrue(FishRequestRules.IsOpen(3, due));
            Assert.IsTrue(FishRequestRules.IsOpen(5, due), "the due day itself still counts");
            Assert.IsFalse(FishRequestRules.IsOpen(6, due));
            Assert.AreEqual(2, FishRequestRules.DaysLeft(3, due));
            Assert.AreEqual(0, FishRequestRules.DaysLeft(5, due));
            Assert.AreEqual(0, FishRequestRules.DaysLeft(8, due));
        }

        [Test]
        public void ThereIsAGapBeforeTheNextRequest()
        {
            Assert.AreEqual(5, FishRequestRules.NextOffer(3, 1));
            Assert.AreEqual(4, FishRequestRules.NextOffer(3, 0));
        }

        [Test]
        public void ItPaysMoreThanTheFishIsWorth()
        {
            Assert.AreEqual(4800, FishRequestRules.Reward(1200, 4f));
            Assert.AreEqual(1800, FishRequestRules.Reward(1200, 1.5f));
        }

        [Test]
        public void TheCollectorVisitsOnlyWithANewRequestToMake()
        {
            Assert.IsTrue(FishRequestRules.ShouldVisit(0.1f, 0.05f, false, true, true), "an offer is due");
            Assert.IsFalse(FishRequestRules.ShouldVisit(0.1f, 0.05f, false, true, false), "open request or cooling down");
            Assert.IsFalse(FishRequestRules.ShouldVisit(0.1f, 0.05f, true, true, true), "already here");
            Assert.IsFalse(FishRequestRules.ShouldVisit(0.1f, 0.05f, false, false, true), "shop shut");
            Assert.IsFalse(FishRequestRules.ShouldVisit(0.1f, 0.5f, false, true, true), "unlucky roll");
        }

        [Test]
        public void TheCollectorReturnsOnTheDayAnAcceptedRequestIsDue()
        {
            Assert.IsTrue(FishRequestRules.ShouldReturn(true, 3, 3, false));
            Assert.IsFalse(FishRequestRules.ShouldReturn(true, 2, 3, false), "too early");
            Assert.IsFalse(FishRequestRules.ShouldReturn(false, 3, 3, false), "nobody accepted");
            Assert.IsFalse(FishRequestRules.ShouldReturn(true, 3, 3, true), "already here");
        }

        [Test]
        public void ARequestSurvivesASave()
        {
            SaveData data = new SaveData();
            data.fishRequest = new SavedFishRequest { recorded = true, fish = "Guppy", dueDay = 5, nextOffer = 7 };

            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));

            Assert.IsTrue(read.fishRequest.recorded);
            Assert.AreEqual("Guppy", read.fishRequest.fish);
            Assert.AreEqual(5, read.fishRequest.dueDay);
            Assert.AreEqual(7, read.fishRequest.nextOffer);
        }

        [Test]
        public void ASaveFromBeforeRequestsRecordsNone()
        {
            SaveData read = JsonUtility.FromJson<SaveData>("{\"day\":2}");

            Assert.IsFalse(read.fishRequest.recorded);
        }
    }
}
