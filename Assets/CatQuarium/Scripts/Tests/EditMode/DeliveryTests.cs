using CatQuarium.Shop.Deliveries;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class DeliveryTests
    {
        private DeliverySO _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<DeliverySO>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void ANearerDoorPaysLessAndAllowsLessTime()
        {
            Assert.Less(DeliveryRules.Pay(_config, 10f), DeliveryRules.Pay(_config, 60f));
            Assert.Less(DeliveryRules.TimeLimit(_config, 10f), DeliveryRules.TimeLimit(_config, 60f));
            Assert.GreaterOrEqual(DeliveryRules.TimeLimit(_config, 0f), _config.MinSeconds);
        }

        [Test]
        public void TheTipFallsAsTheTimeRunsOut()
        {
            Assert.AreEqual(1000, DeliveryRules.Tip(1000, 0f, 60f, 1f), "instant");
            Assert.AreEqual(500, DeliveryRules.Tip(1000, 30f, 60f, 1f), "half the time");
            Assert.AreEqual(0, DeliveryRules.Tip(1000, 60f, 60f, 1f), "none left");
            Assert.AreEqual(0, DeliveryRules.Tip(1000, 90f, 60f, 1f), "late, never negative");
            Assert.AreEqual(250, DeliveryRules.Tip(1000, 30f, 60f, 0.5f), "a smaller maximum");
            Assert.AreEqual(0, DeliveryRules.Tip(1000, 0f, 0f, 1f), "no time allowed");
        }

        [Test]
        public void ArrivalIgnoresHeightAndCountsTheEdge()
        {
            Vector3 door = new Vector3(10f, 22f, 10f);

            Assert.IsTrue(DeliveryRules.IsAtDoor(new Vector3(12f, 25f, 10f), door, 3f));
            Assert.IsTrue(DeliveryRules.IsAtDoor(new Vector3(13f, 22f, 10f), door, 3f));
            Assert.IsFalse(DeliveryRules.IsAtDoor(new Vector3(13.1f, 22f, 10f), door, 3f));
        }

        [Test]
        public void TheMarkerSitsOnADoorInView()
        {
            Vector2 at = DeliveryRules.MarkerPosition(new Vector3(0.3f, 0.6f, 5f), 0.1f, out bool off);
            Assert.IsFalse(off);
            Assert.AreEqual(0.3f, at.x, 0.001f);
            Assert.AreEqual(0.6f, at.y, 0.001f);
        }

        [Test]
        public void TheMarkerIsHeldAtTheEdgeTowardADoorOutOfView()
        {
            Vector2 right = DeliveryRules.MarkerPosition(new Vector3(2f, 0.5f, 5f), 0.1f, out bool offRight);
            Vector2 up = DeliveryRules.MarkerPosition(new Vector3(0.5f, 3f, 5f), 0.1f, out bool offTop);
            Assert.IsTrue(offRight && offTop);
            Assert.AreEqual(0.9f, right.x, 0.001f);
            Assert.AreEqual(0.5f, right.y, 0.001f);
            Assert.AreEqual(0.9f, up.y, 0.001f);
        }

        [Test]
        public void ADoorBehindPointsTheWayToTurn()
        {
            // Behind and to the left projects mirrored, onto the right.
            Vector2 at = DeliveryRules.MarkerPosition(new Vector3(0.8f, 0.5f, -5f), 0.1f, out bool off);
            Assert.IsTrue(off);
            Assert.AreEqual(0.1f, at.x, 0.001f);

            Vector2 dead = DeliveryRules.MarkerPosition(new Vector3(0.5f, 0.5f, -5f), 0.1f, out _);
            Assert.AreEqual(0.1f, dead.y, 0.001f);
        }

        [Test]
        public void AParcelCountsOnlyAtTheDoorAndWithItsCourier()
        {
            Vector3 door = new Vector3(10f, 22f, 10f);
            Vector3 near = new Vector3(11f, 22f, 10f), far = new Vector3(30f, 22f, 10f);

            Assert.IsTrue(DeliveryRules.IsDelivered(near, door, 3f, true, false), "carried");
            Assert.IsTrue(DeliveryRules.IsDelivered(near, door, 3f, false, true), "on the courier's bicycle");
            Assert.IsFalse(DeliveryRules.IsDelivered(near, door, 3f, false, false), "left on the ground or on someone else's bicycle");
            Assert.IsFalse(DeliveryRules.IsDelivered(far, door, 3f, true, true), "too far");
        }

        [Test]
        public void TheClockReadsMinutesAndSeconds()
        {
            Assert.AreEqual("1:05", DeliveryRules.Clock(65));
            Assert.AreEqual("0:09", DeliveryRules.Clock(9));
            Assert.AreEqual(0, DeliveryRules.SecondsLeft(70f, 60f));
            Assert.AreEqual(11, DeliveryRules.SecondsLeft(49.5f, 60f), "partial seconds round up");
        }
    }
}
