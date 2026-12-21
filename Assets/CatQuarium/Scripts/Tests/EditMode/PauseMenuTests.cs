using CatQuarium.Player.Menu;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class PauseMenuTests
    {
        [Test]
        public void AHostAloneFreezesTheWorld()
        {
            Assert.IsTrue(PauseMenu.ShouldFreeze(true, true, 1));
        }

        [TestCase(true, true, 2)]
        [TestCase(true, true, 4)]
        [TestCase(true, false, 1)]
        [TestCase(false, true, 1)]
        public void AnyoneElsePlayingKeepsTheWorldGoing(bool open, bool hosting, int connections)
        {
            Assert.IsFalse(PauseMenu.ShouldFreeze(open, hosting, connections));
        }
    }
}
