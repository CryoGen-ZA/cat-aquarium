using CatQuarium.Shop;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class ShopSignTests
    {
        [TestCase(0, 1, false)]
        [TestCase(3, 3, true)]
        [TestCase(3, 4, false)]
        [TestCase(0, 0, false)]
        public void TheShopIsOpenOnlyOnTheDayItWasOpened(int openedOn, int today, bool open)
        {
            Assert.That(ShopSign.IsOpenOn(openedOn, today, false), Is.EqualTo(open));
        }

        [Test]
        public void TheShopIsShutAtNightEvenIfOpenedThatDay()
        {
            Assert.That(ShopSign.IsOpenOn(3, 3, true), Is.False);
        }
    }
}
