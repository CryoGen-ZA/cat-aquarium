using CatQuarium.Shop.Checkout;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class TillSaleTests
    {
        // 12.35 paid for with 20.00: one 20 note, and 7.65 to give back.
        private static TillSale Sale() => new TillSale(1235, 2000);

        [Test]
        public void ChangeWaitsUntilTheMoneyIsIn()
        {
            TillSale sale = Sale();

            Assert.IsFalse(sale.AddChange(500));
            Assert.IsTrue(sale.Collect(0));
            Assert.IsTrue(sale.AddChange(500));

            Assert.That(sale.ChangeOut, Is.EqualTo(500));
        }

        [Test]
        public void APieceIsCollectedOnce()
        {
            TillSale sale = Sale();

            sale.Collect(0);

            Assert.IsFalse(sale.Collect(0));
            Assert.IsFalse(sale.Collect(1));
            Assert.That(sale.Received, Is.EqualTo(2000));
        }

        [Test]
        public void EnoughOnlyOnceTheChangeIsCovered()
        {
            TillSale sale = Sale();
            sale.Collect(0);
            sale.AddChange(500);
            sale.AddChange(200);
            Assert.IsFalse(sale.IsEnough);

            sale.AddChange(50);
            sale.AddChange(10);
            sale.AddChange(5);

            Assert.IsTrue(sale.IsEnough);
            Assert.That(sale.ChangeOut, Is.EqualTo(sale.ChangeDue));
        }

        [Test]
        public void ChangeCanBeTakenBack()
        {
            TillSale sale = Sale();
            sale.Collect(0);
            sale.AddChange(500);
            sale.AddChange(200);

            sale.TakeBack(0);

            Assert.That(sale.Change, Is.EqualTo(new[] { 200 }));
            Assert.That(sale.ChangeOut, Is.EqualTo(200));
        }

        [Test]
        public void ThereIsNoSuchCoinAsThree()
        {
            TillSale sale = Sale();
            sale.Collect(0);

            Assert.IsFalse(sale.AddChange(300));
        }
    }
}
