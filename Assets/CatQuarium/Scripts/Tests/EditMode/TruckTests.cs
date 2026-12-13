using CatQuarium.Core.Save;
using CatQuarium.Shop.Stock;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class TruckTests
    {
        private static readonly Vector3 Start = new Vector3(515f, 22f, 273.5f);
        private static readonly Vector3 Turn = new Vector3(488f, 22f, 273.4f);
        private static readonly Vector3 Park = new Vector3(488f, 22f, 264.6f);
        private static readonly Vector3 Exit = new Vector3(461f, 22f, 273.5f);
        private static readonly Quaternion Facing = Quaternion.LookRotation(Vector3.forward);

        [Test]
        public void TheTruckDrivesToTheTurnTurnsAndReversesIn()
        {
            var steps = TruckRoute.Arrive(Start, Turn, Park, Facing, 6f, 2.5f);

            Assert.AreEqual(3, steps.Count);
            Assert.AreEqual(Turn, steps[0].To);
            Assert.IsTrue(steps[0].FaceMotion);
            Assert.AreEqual(0f, steps[1].Speed, "it turns on the spot");
            Assert.AreEqual(Park, steps[2].To);
            Assert.IsFalse(steps[2].FaceMotion, "reversing keeps the cab facing the road");
            Assert.Less(Quaternion.Angle(Facing, steps[2].Facing), 0.01f);
        }

        [Test]
        public void ReversingGoesAwayFromTheWayTheCabFaces()
        {
            // The cab faces the turn point, and the parking spot is on the far side of the truck from it.
            Vector3 cab = Facing * Vector3.forward;
            Vector3 reverse = (Park - Turn).normalized;

            Assert.Less(Vector3.Dot(cab, reverse), -0.99f);
        }

        [Test]
        public void TheTruckLeavesAheadThenTurnsToTheExit()
        {
            var steps = TruckRoute.Leave(Turn, Park, Facing, Exit, 6f, 2.5f);

            Assert.AreEqual(Turn, steps[0].To);
            Assert.AreEqual(0f, steps[1].Speed);
            Vector3 away = (Exit - Turn).normalized;
            Assert.Greater(Vector3.Dot(steps[1].Facing * Vector3.forward, away), 0.99f);
            Assert.AreEqual(Exit, steps[2].To);
            Assert.IsTrue(steps[2].FaceMotion);
        }

        [TestCase(0f, 0f, 0f, true)]
        [TestCase(0.9f, 0.7f, 1.6f, true)]
        [TestCase(1.1f, 0f, 0f, false)]
        [TestCase(0f, 0.9f, 0f, false)]
        [TestCase(0f, 0f, -1.8f, false)]
        public void OnlyCratesWithinTheBedCountAsOnTheTruck(float x, float y, float z, bool on)
        {
            Assert.AreEqual(on, TruckRoute.IsOnBed(new Vector3(x, y, z), new Vector3(2f, 1.6f, 3.4f)));
        }

        [Test]
        public void TheComputerSaysWhatTheTruckIsDoing()
        {
            StringAssert.Contains("Order", StockDelivery.Describe(DeliveryStatus.Idle, 0, 12));
            StringAssert.Contains("full", StockDelivery.Describe(DeliveryStatus.Idle, 12, 12));
            StringAssert.Contains("3 crate", StockDelivery.Describe(DeliveryStatus.Waiting, 3, 12));
            StringAssert.Contains("Unload", StockDelivery.Describe(DeliveryStatus.Parked, 0, 12));
        }

        [Test]
        public void OrdersAndAParkedTruckSurviveASave()
        {
            SaveData data = new SaveData();
            data.delivery.pending.Add("FishFood");
            data.delivery.pending.Add("Net");
            data.delivery.truckParked = true;

            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));

            CollectionAssert.AreEqual(new[] { "FishFood", "Net" }, read.delivery.pending);
            Assert.IsTrue(read.delivery.truckParked);
        }

        [Test]
        public void ASaveFromBeforeTrucksHasNoDelivery()
        {
            SaveData read = JsonUtility.FromJson<SaveData>("{\"day\":2}");

            Assert.IsNotNull(read.delivery);
            Assert.IsEmpty(read.delivery.pending);
            Assert.IsFalse(read.delivery.truckParked);
        }
    }
}
