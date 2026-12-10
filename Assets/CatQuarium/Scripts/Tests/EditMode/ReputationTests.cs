using System.Collections.Generic;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Shop.Reputation;
using CatQuarium.Core.Save;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class ReputationTests
    {
        private ReputationSO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ReputationSO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void VisitsAreRatedByHowTheyWereServed()
        {
            Assert.AreEqual(100f, ReputationRules.Rate(_config, true, 3, 3, false, false));
            Assert.AreEqual(75f, ReputationRules.Rate(_config, true, 1, 2, true, false));
            Assert.AreEqual(30f, ReputationRules.Rate(_config, false, 0, 2, false, false));
            Assert.AreEqual(0f, ReputationRules.Rate(_config, false, 1, 2, true, false));
            Assert.AreEqual(85f, ReputationRules.Rate(_config, true, 2, 2, false, true));
            Assert.AreEqual(0f, ReputationRules.Rate(_config, false, 0, 2, true, true));
        }

        [Test]
        public void ADirtyStoreMarksRatingsDown()
        {
            Assert.AreEqual(1f, ReputationRules.Upkeep(_config, DirtLevel.Clean, 0f), 0.001f);
            Assert.AreEqual(0.7f, ReputationRules.Upkeep(_config, DirtLevel.Dirty, 0f), 0.001f);
            Assert.AreEqual(0.4f, ReputationRules.Upkeep(_config, DirtLevel.Filthy, 0f), 0.001f);
            Assert.AreEqual(0.85f, ReputationRules.Upkeep(_config, DirtLevel.Clean, 0.5f), 0.001f);
        }

        [Test]
        public void ReputationMovesALittleWithEachVisit()
        {
            Assert.AreEqual(54f, ReputationRules.After(50f, 100f, 0.08f), 0.001f);
            Assert.AreEqual(46f, ReputationRules.After(50f, 0f, 0.08f), 0.001f);

            float reputation = 50f;
            for (int i = 0; i < 40; i++)
            {
                reputation = ReputationRules.After(reputation, 100f, 0.08f);
            }

            Assert.Greater(reputation, 95f);
            Assert.LessOrEqual(reputation, 100f);
        }

        [Test]
        public void AMiddlingReputationChangesNothingAndTheEndsDo()
        {
            Assert.AreEqual(1f, ReputationRules.At(_config.Visitors, 50f), 0.001f);
            Assert.AreEqual(0.6f, ReputationRules.At(_config.Visitors, 0f), 0.001f);
            Assert.AreEqual(1.5f, ReputationRules.At(_config.Visitors, 100f), 0.001f);
            Assert.AreEqual(0.925f, ReputationRules.At(_config.Prices, 25f), 0.001f);
        }

        [Test]
        public void ScaledWantsTurnTheFractionIntoAChance()
        {
            Assert.AreEqual(3, ReputationRules.ScaleWants(2, 1.25f, 0.4, 6));
            Assert.AreEqual(2, ReputationRules.ScaleWants(2, 1.25f, 0.6, 6));
            Assert.AreEqual(1, ReputationRules.ScaleWants(1, 0.75f, 0.9, 6));
            Assert.AreEqual(6, ReputationRules.ScaleWants(4, 2f, 0.0, 6));
        }

        [Test]
        public void RepeatedDecorationsAreWorthLessEachTime()
        {
            Assert.AreEqual(0f, ReputationRules.Repeated(3f, 0, 0.5f));
            Assert.AreEqual(3f, ReputationRules.Repeated(3f, 1, 0.5f), 0.001f);
            Assert.AreEqual(5.25f, ReputationRules.Repeated(3f, 3, 0.5f), 0.001f);
        }

        [Test]
        public void ADisplayTankIsWorthMoreTheBetterItIsDoneUp()
        {
            Assert.AreEqual(3f, ReputationRules.DisplayTank(_config, 0, 0, false, 0, false), 0.001f);
            Assert.AreEqual(9f, ReputationRules.DisplayTank(_config, 6, 3, false, 0, false), 0.001f);
            Assert.AreEqual(15f, ReputationRules.DisplayTank(_config, 20, 9, true, 12, false), 0.001f);
            Assert.AreEqual(3f, ReputationRules.DisplayTank(_config, 20, 9, true, 12, true), 0.001f);
        }

        [Test]
        public void OnlyTheBestDisplayTankCountsInFull()
        {
            Assert.AreEqual(17f, ReputationRules.DisplayTanks(new List<float> { 4f, 15f }, 0.5f), 0.001f);
            Assert.AreEqual(0f, ReputationRules.DisplayTanks(new List<float>(), 0.5f));
        }

        [Test]
        public void ReputationIsSavedAndOlderSavesHaveNone()
        {
            SaveData saved = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { reputation = 72.5f }));
            Assert.AreEqual(72.5f, saved.reputation);

            SaveData old = JsonUtility.FromJson<SaveData>("{\"version\":3}");
            Assert.AreEqual(SaveData.NoReputation, old.reputation);
        }
    }
}
