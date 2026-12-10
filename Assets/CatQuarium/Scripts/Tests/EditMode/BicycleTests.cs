using CatQuarium.Environment.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class BicycleTests
    {
        private const float Wheelbase = 1.1f;

        private BicycleSO _bike;
        private GameObject _zoneObject;

        [SetUp]
        public void SetUp()
        {
            _bike = ScriptableObject.CreateInstance<BicycleSO>();
            _zoneObject = new GameObject("Zone");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_bike);
            Object.DestroyImmediate(_zoneObject);
        }

        [Test]
        public void SteeringTightensLessAtSpeed()
        {
            float standing = BicycleMotor.MaxSteer(_bike, 0f, Wheelbase);
            float fast = BicycleMotor.MaxSteer(_bike, _bike.TopSpeed, Wheelbase);

            Assert.That(standing, Is.EqualTo(_bike.MaxTurnDegrees * Mathf.Deg2Rad));
            Assert.That(fast, Is.LessThan(standing));
            Assert.That(BicycleMotor.MaxSteer(_bike, 100f, Wheelbase),
                Is.EqualTo(_bike.MinTurnDegrees * Mathf.Deg2Rad));
        }

        [Test]
        public void PedallingStopsAddingSpeedAtTheTopSpeed()
        {
            Assert.That(BicycleMotor.DriveScale(_bike, 0f, 1f, false), Is.EqualTo(1f));
            Assert.That(BicycleMotor.DriveScale(_bike, _bike.TopSpeed, 1f, false), Is.Zero);
            Assert.That(BicycleMotor.DriveScale(_bike, _bike.TopSpeed, 1f, true), Is.EqualTo(1f));
        }

        [Test]
        public void BackPedallingSlowsFullyThenStopsAtTheReverseSpeed()
        {
            Assert.That(BicycleMotor.DriveScale(_bike, 5f, -1f, false), Is.EqualTo(1f));
            Assert.That(BicycleMotor.DriveScale(_bike, -_bike.ReverseSpeed, -1f, false), Is.Zero);
        }

        [Test]
        public void HillsAreOnlyEasedGoingUp()
        {
            // Ground rising towards +Z.
            Vector3 slope = Quaternion.Euler(-20f, 0f, 0f) * Vector3.up;
            float pull = -Physics.gravity.y * Mathf.Sin(20f * Mathf.Deg2Rad);

            Assert.That(BicycleMotor.HillBoost(_bike, slope, Vector3.forward),
                Is.EqualTo(pull * _bike.HillAssist).Within(0.01f));
            Assert.That(BicycleMotor.HillBoost(_bike, slope, Vector3.back), Is.Zero);
            Assert.That(BicycleMotor.HillBoost(_bike, Vector3.up, Vector3.forward), Is.Zero);
        }

        [Test]
        public void PitchFollowsTheGroundButRollStaysLevel()
        {
            Vector3 uphill = Quaternion.Euler(-20f, 0f, 0f) * Vector3.up;
            Vector3 sideways = Quaternion.Euler(0f, 0f, 20f) * Vector3.up;

            Assert.That(Vector3.Angle(BicycleMotor.TargetUp(uphill, Vector3.forward), uphill), Is.LessThan(0.1f));
            Assert.That(Vector3.Angle(BicycleMotor.TargetUp(sideways, Vector3.forward), Vector3.up), Is.LessThan(0.1f));
        }

        [Test]
        public void ANewBicycleGoesToTheFirstEmptyPlace()
        {
            Vector3[] places = { Vector3.zero, Vector3.right, Vector3.right * 2f };

            Assert.That(BicycleStand.FreePlace(places, new Vector3[0]), Is.Zero);
            Assert.That(BicycleStand.FreePlace(places, new[] { Vector3.zero, Vector3.right * 2f }), Is.EqualTo(1));
            Assert.That(BicycleStand.FreePlace(places, new[] { Vector3.forward * 9f }), Is.Zero);
            Assert.That(BicycleStand.FreePlace(places, places), Is.EqualTo(-1));
        }

        [Test]
        public void ARiddenBicycleIsNeverRemovedAndOneAtHomeGoesFirst()
        {
            Assert.That(BicycleStand.ChooseToRemove(new[] { true, true }, new[] { false, true }), Is.EqualTo(1));
            Assert.That(BicycleStand.ChooseToRemove(new[] { false, true }, new[] { true, false }), Is.EqualTo(1));
            Assert.That(BicycleStand.ChooseToRemove(new[] { false }, new[] { true }), Is.EqualTo(-1));
        }

        [Test]
        public void ZoneBlocksRidingInButNotOut()
        {
            NoRidingZone zone = _zoneObject.AddComponent<NoRidingZone>();
            SerializedObject serialized = new SerializedObject(zone);
            serialized.FindProperty("size").vector2Value = new Vector2(10f, 8f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _zoneObject.transform.SetPositionAndRotation(new Vector3(20f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            // Turned a quarter, the zone reaches 4 m along X and 5 m along Z.
            Vector3 outside = new Vector3(24.5f, 0f, 0f);
            Vector3 edge = new Vector3(23.5f, 0f, 0f);
            Vector3 inside = new Vector3(22f, 0f, 0f);

            Assert.That(zone.Blocks(outside, edge), Is.True);
            Assert.That(zone.Blocks(edge, inside), Is.True);
            Assert.That(zone.Blocks(inside, edge), Is.False);
            Assert.That(zone.Blocks(outside, new Vector3(24.5f, 0f, 3f)), Is.False);
        }
    }
}
