using CatQuarium.Building;
using CatQuarium.Economy;
using CatQuarium.Expenses;
using CatQuarium.Upgrades;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class RunningCostTests
    {
        private const int Hours = 12;

        private static T Load<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>($"Assets/CatQuarium/Config/{path}.asset");
        }

        private static RunningCosts CostsOf(string item)
        {
            return Load<PlaceableSO>($"Building/{item}").RunningCosts;
        }

        [Test]
        public void AnEmptyShopPaysOnlyRent()
        {
            Charges charges = new Charges();
            charges.Add(Load<EconomySO>("Economy").BaseRunningCosts);

            Assert.That(charges.Rent, Is.GreaterThan(0));
            Assert.That(charges.PerHour, Is.Zero);
        }

        [TestCase("TankShelf")]
        [TestCase("ProductShelf")]
        public void ShelvingCostsNothingToRun(string item)
        {
            Assert.That(CostsOf(item).IsFree, Is.True);
        }

        [Test]
        public void TheCashRegisterUsesOnlyElectricity()
        {
            RunningCosts costs = CostsOf("CashRegister");

            Assert.That(costs.Electricity, Is.GreaterThan(0));
            Assert.That(costs.Water, Is.Zero);
            Assert.That(costs.Rent, Is.Zero);
        }

        [TestCase("SmallTank")]
        [TestCase("MediumTank")]
        [TestCase("LargeTank")]
        public void ATankUsesElectricityAndWater(string item)
        {
            RunningCosts costs = CostsOf(item);

            Assert.That(costs.Electricity, Is.GreaterThan(0));
            Assert.That(costs.Water, Is.GreaterThan(0));
        }

        [Test]
        public void EveryCopyAddsItsCost()
        {
            Charges charges = new Charges();
            charges.Add(new RunningCosts(0, 0.4f, 0.35f));
            charges.Add(new RunningCosts(0, 0.4f, 0.35f));

            Assert.That(charges.Electricity, Is.EqualTo(80));
            Assert.That(charges.Water, Is.EqualTo(70));
            Assert.That(charges.PerDay(Hours), Is.EqualTo(1800));
        }

        [TestCase(0, 0)]
        [TestCase(1, 3000)]
        [TestCase(3, 16000)]
        public void EveryOwnedTierAddsItsRent(int level, int rent)
        {
            UpgradeCatalogSO catalog = Load<UpgradeCatalogSO>("Upgrades");
            Charges charges = new Charges();

            charges.Add(catalog.Find(UpgradeKind.StoreExpansion), level);

            Assert.That(charges.Rent, Is.EqualTo(rent));
        }

        [Test]
        public void PersonalUpgradesCostNothingToRun()
        {
            foreach (UpgradeTrack track in Load<UpgradeCatalogSO>("Upgrades").Tracks)
            {
                if (track.Scope != UpgradeScope.Personal) continue;

                foreach (UpgradeTier tier in track.Tiers)
                {
                    Assert.That(tier.RunningCosts.IsFree, Is.True, tier.Name);
                }
            }
        }

        [Test]
        public void SomethingRemovedPartWayThroughTheDayIsStillBilledForItsHours()
        {
            Charges withTank = new Charges();
            withTank.Add(new RunningCosts(0, 0.4f, 0.35f));
            Usage usage = new Usage();

            usage.Add(withTank, 5);
            usage.Add(new Charges(), 7);

            Assert.That(usage.Bill(0), Is.EqualTo(375));
        }

        [Test]
        public void ADayMeteredInSmallStepsCostsThePerDayFigure()
        {
            Charges charges = new Charges();
            charges.Add(new RunningCosts(20, 0.35f, 0.15f));
            Usage usage = new Usage();

            for (int i = 0; i < 1000; i++)
            {
                usage.Add(charges, Hours / 1000.0);
            }

            Assert.That(usage.Bill(charges.Rent), Is.EqualTo(charges.PerDay(Hours)));
        }

        [Test]
        public void SomethingFreeToRunIsNotDescribed()
        {
            Assert.That(new RunningCosts().Describe(Hours), Is.Empty);
            Assert.That(new RunningCosts(0, 0.25f, 0.15f).Describe(Hours), Is.EqualTo("+0.40/h, 4.80 Fins/day"));
        }
    }
}
