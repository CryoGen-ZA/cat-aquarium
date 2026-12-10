using CatQuarium.Shop.Computer;
using CatQuarium.Shop.Stock;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class ComputerTests
    {
        private static readonly Vector2 Size = new Vector2(1200f, 800f);

        private Transform _screen;

        [SetUp]
        public void SetUp()
        {
            // As on the desk: turned to face the +Z side.
            _screen = new GameObject("Screen").transform;
            _screen.SetPositionAndRotation(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 180f, 0f));
            _screen.localScale = new Vector3(0.54f, 0.36f, 1f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_screen.gameObject);
        }

        [Test]
        public void TheMouseLandsWhereItPointsOnTheMonitor()
        {
            // The viewer's left is +X, as they look towards -Z.
            Vector2 topLeft = ComputerDesktop.PanelPoint(Towards(new Vector3(0.27f, 1.18f, 0f)), _screen, Size);
            Vector2 middle = ComputerDesktop.PanelPoint(Towards(new Vector3(0f, 1f, 0f)), _screen, Size);
            Vector2 low = ComputerDesktop.PanelPoint(Towards(new Vector3(-0.135f, 0.91f, 0f)), _screen, Size);

            Assert.That(Vector2.Distance(topLeft, Vector2.zero), Is.LessThan(1f));
            Assert.That(Vector2.Distance(middle, new Vector2(600f, 400f)), Is.LessThan(1f));
            Assert.That(Vector2.Distance(low, new Vector2(900f, 600f)), Is.LessThan(1f));
        }

        [Test]
        public void PointingPastTheMonitorHitsNothing()
        {
            Vector2 point = ComputerDesktop.PanelPoint(Towards(new Vector3(0.4f, 1f, 0f)), _screen, Size);

            Assert.IsTrue(float.IsNaN(point.x));
        }

        [Test]
        public void ACrateNeedsRoomAndMoney()
        {
            Assert.IsNull(PlayerCarrier.OrderRefusal(true, 4800, 4800));
            Assert.AreEqual("Not enough Fins", PlayerCarrier.OrderRefusal(true, 4800, 4795));
            Assert.AreEqual("No room", PlayerCarrier.OrderRefusal(false, 4800, 100000));
        }

        private static Ray Towards(Vector3 target)
        {
            Vector3 eye = target + new Vector3(0f, 0f, 0.4f);
            return new Ray(eye, target - eye);
        }
    }
}
