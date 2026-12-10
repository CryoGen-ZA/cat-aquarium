using CatQuarium.Shop.Economy;
using CatQuarium.Core.Save;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class EconomyTests
    {
        [TestCase(500, 25, 525)]
        [TestCase(500, -600, -100)]
        [TestCase(-int.MaxValue, -5, -int.MaxValue)]
        [TestCase(int.MaxValue, 5, int.MaxValue)]
        public void TheBalanceStaysWithinBounds(int balance, int change, int expected)
        {
            Assert.That(BusinessAccount.After(balance, change), Is.EqualTo(expected));
        }

        [TestCase(-5, 0)]
        [TestCase(-5, 5)]
        public void NothingCanBeBoughtInDebt(int balance, int cost)
        {
            Assert.That(BusinessAccount.CanAfford(balance, cost), Is.False);
        }

        [TestCase(10, -1, 9)]
        [TestCase(3, -10, 0)]
        [TestCase(95, 10, 100)]
        public void APriceStaysBetweenNothingAndTheMost(int price, int step, int expected)
        {
            Assert.That(PriceList.Stepped(price, step, 100), Is.EqualTo(expected));
        }

        [Test]
        public void ASaveFromBeforeMoneyIsToldApartFromAnEmptyAccount()
        {
            Assert.That(JsonUtility.FromJson<SaveData>("{\"version\": 1}").fins, Is.EqualTo(SaveData.NoFins));
            Assert.That(JsonUtility.FromJson<SaveData>("{\"version\": 1, \"fins\": 0}").fins, Is.Zero);
        }
    }
}
