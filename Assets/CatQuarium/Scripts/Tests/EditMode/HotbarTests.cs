using CatQuarium.Player.Equipment;
using CatQuarium.Player;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class HotbarTests
    {
        [Test]
        public void ItemsFillTheFirstFreeSlotButNeverThePaws()
        {
            HotbarSlots slots = new HotbarSlots(3);

            Assert.IsTrue(slots.TryAdd(7));
            Assert.IsTrue(slots.TryAdd(8));
            Assert.IsFalse(slots.TryAdd(9));
            Assert.AreEqual(HotbarSlots.Empty, slots.Get(HotbarSlots.PawsSlot));
            Assert.AreEqual(7, slots.Get(1));
            Assert.AreEqual(8, slots.Get(2));
        }

        [Test]
        public void TakingAnItemLeavesAGapThatTheNextOneFills()
        {
            HotbarSlots slots = new HotbarSlots(4);
            slots.TryAdd(1);
            slots.TryAdd(2);

            Assert.IsTrue(slots.TryTake(1, out int taken, out _));
            Assert.AreEqual(1, taken);
            Assert.AreEqual(2, slots.Get(2));

            slots.TryAdd(3);
            Assert.AreEqual(3, slots.Get(1));
        }

        [Test]
        public void NothingCanBeTakenFromAnEmptyOrMissingSlot()
        {
            HotbarSlots slots = new HotbarSlots(3);

            Assert.IsFalse(slots.TryTake(HotbarSlots.PawsSlot, out _, out _));
            Assert.IsFalse(slots.TryTake(1, out _, out _));
            Assert.IsFalse(slots.TryTake(5, out _, out _));
            Assert.IsFalse(slots.TryTake(-1, out _, out _));
        }

        [Test]
        public void AnItemKeepsItsHomeThroughTheHotbar()
        {
            HotbarSlots slots = new HotbarSlots(4);
            slots.TryAdd(0, 3);
            slots.TryAdd(0);

            slots.TryTake(1, out _, out int home);
            slots.TryTake(2, out _, out int none);

            Assert.AreEqual(3, home);
            Assert.AreEqual(HotbarSlots.NoHome, none);
        }

        [Test]
        public void OnlyTheItemWithAHomeIsMovedToAnother()
        {
            HotbarSlots slots = new HotbarSlots(4);
            slots.TryAdd(0, 1);
            slots.TryAdd(0, 2);
            slots.TryAdd(0, 3);
            slots.TryTake(3, out _, out _);

            slots.ReplaceHome(2, 5);
            slots.ReplaceHome(3, 6);
            slots.TryTake(1, out _, out int untouched);
            slots.TryTake(2, out _, out int moved);

            Assert.AreEqual(1, untouched);
            Assert.AreEqual(5, moved);
        }

        [Test]
        public void SteppingPastEitherEndWrapsRound()
        {
            Assert.AreEqual(4, SelectionInput.Wrap(-1, 5));
            Assert.AreEqual(0, SelectionInput.Wrap(5, 5));
            Assert.AreEqual(2, SelectionInput.Wrap(2, 5));
        }
    }
}
