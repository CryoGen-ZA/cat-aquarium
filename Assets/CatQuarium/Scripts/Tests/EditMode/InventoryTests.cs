using CatQuarium.Core.Items;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class InventoryTests
    {
        [Test]
        public void AddingStopsAtCapacity()
        {
            Inventory<string> inventory = new Inventory<string>(2);

            Assert.IsTrue(inventory.TryAdd("a"));
            Assert.IsTrue(inventory.TryAdd("b"));
            Assert.IsTrue(inventory.IsFull);
            Assert.IsFalse(inventory.TryAdd("c"));
            CollectionAssert.AreEqual(new[] { "a", "b" }, inventory.Items);
        }

        [Test]
        public void RemovingByPositionMakesRoom()
        {
            Inventory<string> inventory = new Inventory<string>(2);
            inventory.TryAdd("a");
            inventory.TryAdd("b");

            inventory.RemoveAt(0);

            Assert.IsFalse(inventory.IsFull);
            CollectionAssert.AreEqual(new[] { "b" }, inventory.Items);
        }

        [Test]
        public void ChangedIsRaisedOnlyWhenContentsChange()
        {
            Inventory<string> inventory = new Inventory<string>(1);
            int changes = 0;
            inventory.Changed += () => changes++;

            inventory.TryAdd("a");
            inventory.TryAdd("rejected");
            inventory.RemoveAt(0);

            Assert.AreEqual(2, changes);
        }
    }
}
