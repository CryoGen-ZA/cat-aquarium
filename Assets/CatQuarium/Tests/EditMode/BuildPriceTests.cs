using CatQuarium.Building;
using CatQuarium.Economy;
using NUnit.Framework;
using UnityEditor;

namespace CatQuarium.Tests.EditMode
{
    public class BuildPriceTests
    {
        [Test]
        public void ANewShopCanBuildItsStarterKitWith150FinsLeft()
        {
            EconomySO economy = AssetDatabase.LoadAssetAtPath<EconomySO>("Assets/CatQuarium/Config/Economy.asset");
            int kit = Price("TankShelf") + Price("CashRegister") + Price("SmallTank") * 2;

            Assert.That(economy.StartingBalance - kit, Is.EqualTo(Money.FromFins(150)));
        }

        [TestCase(100, 100, true)]
        [TestCase(99, 100, false)]
        [TestCase(0, 0, true)]
        [TestCase(100, -5, false)]
        public void OnlyWhatTheBalanceCoversCanBeBought(int balance, int cost, bool affordable)
        {
            Assert.That(BusinessAccount.CanAfford(balance, cost), Is.EqualTo(affordable));
        }

        private static int Price(string item)
        {
            return AssetDatabase.LoadAssetAtPath<PlaceableSO>($"Assets/CatQuarium/Config/Building/{item}.asset").Price;
        }
    }
}
