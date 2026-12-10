using CatQuarium.Shop.Economy;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishQualityTests
    {
        [TestCase(0f, false, -1f, 0f)]
        [TestCase(0f, false, 0f, 1f)]
        [TestCase(0.5f, true, 0f, 2.5f)]
        [TestCase(1f, true, 1f, 4f)]
        public void QualityAddsUpFromNothingToFourTimes(float baseQuality, bool mutated, float condition, float expected)
        {
            FishCatch fishCatch = new FishCatch(null, baseQuality, mutated, condition);

            Assert.That(fishCatch.Multiplier, Is.EqualTo(expected).Within(0.001f));
            Assert.That(fishCatch.SaleValue(1000), Is.EqualTo(Money.Round(expected * 1000f)));
        }

        [Test]
        public void LostConditionNeverComesBack()
        {
            FishCatch fishCatch = new FishCatch(null).WithConditionChange(0.5f).WithConditionChange(-0.3f)
                .WithConditionChange(5f);

            Assert.That(fishCatch.Condition, Is.EqualTo(0.7f).Within(0.001f));
        }

        [Test]
        public void ConditionStopsAtItsLimits()
        {
            FishCatch ruined = new FishCatch(null).WithConditionChange(-3f);

            Assert.That(ruined.Condition, Is.EqualTo(-1f));
            Assert.That(ruined.ConditionLost, Is.EqualTo(1f));
            Assert.That(new FishCatch(null).WithConditionChange(3f).Condition, Is.EqualTo(1f));
        }

        [Test]
        public void FishGainInACleanTankAndLoseInADirtyOne()
        {
            TankCareSO care = ScriptableObject.CreateInstance<TankCareSO>();

            Assert.That(care.ConditionChange(0.1f, 5f), Is.Positive);
            Assert.That(care.ConditionChange(0.9f, 5f), Is.Negative);
            Assert.That(care.DirtAfter(0.99f, 1000f), Is.EqualTo(1f));
            Object.DestroyImmediate(care);
        }
    }
}
