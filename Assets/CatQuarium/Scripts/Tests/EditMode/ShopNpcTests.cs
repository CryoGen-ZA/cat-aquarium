using CatQuarium.Environment.Npc;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class ShopNpcTests
    {
        [Test]
        public void TheLinesGoRoundInTurn()
        {
            Assert.AreEqual(1, ShopNpc.NextLine(0, 3));
            Assert.AreEqual(2, ShopNpc.NextLine(1, 3));
            Assert.AreEqual(0, ShopNpc.NextLine(2, 3));
        }

        [Test]
        public void ASingleLineRepeats()
        {
            Assert.AreEqual(0, ShopNpc.NextLine(0, 1));
        }

        [Test]
        public void NoLinesDoesNotCrash()
        {
            Assert.AreEqual(0, ShopNpc.NextLine(0, 0));
        }
    }
}
