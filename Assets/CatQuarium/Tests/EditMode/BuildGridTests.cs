using CatQuarium.Building;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class BuildGridTests
    {
        private static readonly Vector2 Floor = new Vector2(10f, 8f);
        private static readonly Vector2 Shelf = new Vector2(2.6f, 0.7f);
        private static readonly Rect[] Doorways = { new Rect(-1.5f, 2f, 3f, 2f), new Rect(2.5f, -4f, 2f, 2f) };

        [Test]
        public void PointsSnapToTheGrid()
        {
            Assert.IsTrue(Snap(new Vector2(1.13f, -1.9f), out Vector2 snapped));
            Assert.AreEqual(new Vector2(1f, -2f), snapped);
        }

        [Test]
        public void ThingsMustStayOnTheFloor()
        {
            Assert.IsTrue(Snap(new Vector2(-3.5f, -3.5f), out _));
            Assert.IsFalse(Snap(new Vector2(4f, 0f), out _));
            Assert.IsFalse(Snap(new Vector2(0f, -4f), out _));
        }

        [Test]
        public void EveryDoorwayStaysClear()
        {
            Assert.IsFalse(Snap(new Vector2(0f, 3f), out _));
            Assert.IsFalse(Snap(new Vector2(3f, -3f), out _));
            Assert.IsTrue(Snap(new Vector2(-3.5f, 3f), out _));
        }

        private static bool Snap(Vector2 point, out Vector2 snapped)
        {
            return BuildGrid.TrySnap(point, Shelf, Floor, Doorways, 0.5f, out snapped);
        }
    }
}
