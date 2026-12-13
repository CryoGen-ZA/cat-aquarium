using CatQuarium.Shop.Stock;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class SpotStockTests
    {
        [Test]
        public void ItemsMoveOneAtATimeUntilTheSpotIsFull()
        {
            SpotStock crate = new SpotStock(2, 6);
            SpotStock spot = default;

            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(SpotStock.TryMove(ref crate, ref spot, 4));
            }

            Assert.IsFalse(SpotStock.TryMove(ref crate, ref spot, 4));
            Assert.AreEqual(2, spot.Product);
            Assert.AreEqual(4, spot.Count);
            Assert.AreEqual(2, crate.Count);
        }

        [Test]
        public void ASpotHoldsOnlyOneProduct()
        {
            SpotStock crate = new SpotStock(1, 3);
            SpotStock spot = new SpotStock(2, 1);

            Assert.IsFalse(SpotStock.TryMove(ref crate, ref spot, 4));
            Assert.IsFalse(SpotStock.TryMove(ref spot, ref crate, 8));
        }

        [Test]
        public void AnEmptiedSpotTakesAnotherProduct()
        {
            SpotStock spot = new SpotStock(2, 1);
            SpotStock back = new SpotStock(2, 5);
            SpotStock other = new SpotStock(1, 1);

            Assert.IsTrue(SpotStock.TryMove(ref spot, ref back, 6));
            Assert.AreEqual(6, back.Count);
            Assert.IsTrue(SpotStock.TryMove(ref other, ref spot, 4));
            Assert.AreEqual(1, spot.Product);
            Assert.IsTrue(other.IsEmpty);
        }

        [Test]
        public void AFullCrateTakesNothingBack()
        {
            SpotStock spot = new SpotStock(0, 2);
            SpotStock crate = new SpotStock(0, 8);

            Assert.IsFalse(SpotStock.TryMove(ref spot, ref crate, 8));
            Assert.AreEqual(2, spot.Count);
        }

        [Test]
        public void AnEmptiedCrateTakesItemsBackOffAShelf()
        {
            SpotStock crate = new SpotStock(3, 1);
            SpotStock spot = default;
            SpotStock shelved = new SpotStock(2, 2);

            Assert.IsTrue(SpotStock.TryMove(ref crate, ref spot, 4));
            Assert.IsTrue(crate.IsEmpty);
            Assert.IsTrue(SpotStock.TryMove(ref shelved, ref crate, 8));
            Assert.AreEqual(2, crate.Product);
            Assert.AreEqual(1, crate.Count);
        }
    }
}
