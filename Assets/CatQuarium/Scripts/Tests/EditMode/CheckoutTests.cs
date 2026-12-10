using System.Collections.Generic;
using System.Linq;
using CatQuarium.Shop.Customers;
using CatQuarium.Shop.Economy;
using CatQuarium.Core.Save;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace CatQuarium.Tests.EditMode
{
    public class CheckoutTests
    {
        [Test]
        public void EverySumUpToAThousandSplitsExactly()
        {
            List<int> pieces = new List<int>();
            for (int cents = 0; cents <= 100000; cents += Money.Smallest)
            {
                Money.Split(cents, pieces);

                Assert.That(pieces.Sum(), Is.EqualTo(cents));
            }
        }

        [Test]
        public void SplittingUsesTheLargestPiecesFirst()
        {
            List<int> pieces = new List<int>();

            Money.Split(78885, pieces);

            Assert.That(pieces.Select(Money.Face), Is.EqualTo(new[]
                { "500", "200", "50", "20", "10", "5", "2", "1", "0.50", "0.20", "0.10", "0.05" }));
        }

        [TestCase(1234.9, 1235)]
        [TestCase(1232.4, 1230)]
        [TestCase(1232.5, 1235)]
        public void SumsRoundToTheNearestCoin(double cents, int expected)
        {
            Assert.That(Money.Round(cents), Is.EqualTo(expected));
        }

        [Test]
        public void AmountsAreWrittenWithTwoDecimals()
        {
            Assert.That(Money.Format(123405), Is.EqualTo("1,234.05 Fins"));
        }

        [TestCase(500, 1f)]
        [TestCase(1000, 1f)]
        [TestCase(1500, 0.5f)]
        [TestCase(2000, 0f)]
        [TestCase(9000, 0f)]
        public void DearerThingsSellLessOften(int price, float chance)
        {
            Assert.That(ShoppingRules.BuyChance(price, 1000, 2f), Is.EqualTo(chance).Within(0.001f));
        }

        [Test]
        public void NothingIsWantedMoreOftenThanItIsThere()
        {
            Random random = new Random(1);
            List<Want> wants = new List<Want>();
            for (int run = 0; run < 100; run++)
            {
                List<Want> wares = new List<Want> { new Want(false, 0), new Want(false, 0), new Want(true, 3) };

                ShoppingRules.ChooseWants(wares, 4, random, wants);

                Assert.That(wants.Count, Is.EqualTo(3));
                Assert.That(wants.Count(want => want.IsFish), Is.EqualTo(1));
            }
        }

        [Test]
        public void WhatAnotherCustomerIsAfterCannotBeWanted()
        {
            List<Want> wares = new List<Want> { new Want(true, 0), new Want(false, 0), new Want(false, 0) };

            ShoppingRules.RemoveClaimed(wares, new[] { new Want(true, 0), new Want(false, 0), new Want(true, 5) });

            Assert.That(wares, Is.EqualTo(new[] { new Want(false, 0) }));
        }

        [TestCase(WantState.Got)]
        [TestCase(WantState.GivenUp)]
        public void AFinishedWantClaimsNothing(WantState state)
        {
            List<Want> wares = new List<Want> { new Want(true, 0) };
            Want finished = new Want(true, 0);
            finished.State = state;

            ShoppingRules.RemoveClaimed(wares, new[] { finished });

            Assert.That(wares.Count, Is.EqualTo(1));
        }

        [Test]
        public void CashCoversTheTotalWithoutBeingAbsurd()
        {
            Random random = new Random(2);
            for (int total = Money.Smallest; total < 30000; total += 35)
            {
                int cash = ShoppingRules.Tender(total, 0.2f, random);

                Assert.That(cash, Is.GreaterThanOrEqualTo(total));
                Assert.That(cash % Money.Smallest, Is.Zero);
                Assert.That(cash - total, Is.LessThan(50000));
                if (total < 1000)
                {
                    Assert.That(cash, Is.LessThanOrEqualTo(2000));
                }
            }
        }

        [Test]
        public void AlwaysExactWhenCertainTo()
        {
            Assert.That(ShoppingRules.Tender(1235, 1f, new Random(3)), Is.EqualTo(1235));
        }

        [Test]
        public void AnOldSaveHasItsMoneyTurnedIntoCents()
        {
            SaveData data = JsonUtility.FromJson<SaveData>(
                "{\"version\": 1, \"fins\": 500, \"prices\": [{\"item\": \"Guppy\", \"price\": 7}]}");

            data.Upgrade();
            data.Upgrade();

            Assert.That(data.fins, Is.EqualTo(50000));
            Assert.That(data.prices[0].price, Is.EqualTo(700));
        }

        [Test]
        public void ASaveFromBeforeMoneyStaysWithoutAny()
        {
            SaveData data = JsonUtility.FromJson<SaveData>("{\"version\": 1}");

            data.Upgrade();

            Assert.That(data.fins, Is.EqualTo(SaveData.NoFins));
        }
    }
}
