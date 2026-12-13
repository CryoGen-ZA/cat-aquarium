using CatQuarium.Shop.Cleaning;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class DustpanTests
    {
        [TestCase(0, 3, 6, true)]
        [TestCase(3, 3, 6, true)]
        [TestCase(4, 3, 6, false)]
        [TestCase(6, 1, 6, false)]
        [TestCase(0, 0, 6, false)]
        public void ADustpanTakesDirtOnlyUpToItsCapacity(int load, int amount, int capacity, bool fits)
        {
            Assert.AreEqual(fits, PlayerDustpan.CanTake(load, amount, capacity));
        }

        [Test]
        public void TheDustpanMustHoldAFullPatch()
        {
            DirtSO dirt = ScriptableObject.CreateInstance<DirtSO>();
            // The defaults: a patch of up to 3 layers and a dustpan of 6.
            Assert.GreaterOrEqual(dirt.DustpanCapacity, dirt.MostPerSpot);
            Object.DestroyImmediate(dirt);
        }
    }
}
