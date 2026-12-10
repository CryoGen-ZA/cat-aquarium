using CatQuarium.Shop.Building;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class ClearSpaceTests
    {
        // Far above anything in whatever scene is open.
        private static readonly Vector3 Middle = new Vector3(0f, 5000f, 0f);
        private static readonly Vector3 OffMiddle = Middle + new Vector3(0.2f, 0.05f, 0.1f);

        private GameObject _board;

        [SetUp]
        public void SetUp()
        {
            _board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _board.transform.SetPositionAndRotation(Middle, Quaternion.Euler(0f, 90f, 0f));
            _board.transform.localScale = new Vector3(0.7f, 0.1f, 0.7f);
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_board);
        }

        [Test]
        public void ReservedSpotIsRefusedUnlessAskedFor()
        {
            _board.AddComponent<ReservedSpot>();

            Assert.IsFalse(ClearSpace.TryFindRestingPlace(OffMiddle, out _));
        }

        [Test]
        public void ReservedSpotCentresAndTurnsWhatIsPutOnIt()
        {
            _board.AddComponent<ReservedSpot>();
            float yaw = 33f;

            Assert.IsTrue(ClearSpace.TryFindRestingPlace(OffMiddle, ref yaw, out Vector3 resting));
            Assert.AreEqual(Middle.x, resting.x, 0.001f);
            Assert.AreEqual(Middle.y + 0.05f, resting.y, 0.001f);
            Assert.AreEqual(Middle.z, resting.z, 0.001f);
            Assert.AreEqual(90f, yaw, 0.001f);
        }

        [Test]
        public void OpenSurfaceKeepsThePointAndTurn()
        {
            float yaw = 33f;

            Assert.IsTrue(ClearSpace.TryFindRestingPlace(OffMiddle, ref yaw, out Vector3 resting));
            Assert.AreEqual(OffMiddle.x, resting.x, 0.001f);
            Assert.AreEqual(OffMiddle.z, resting.z, 0.001f);
            Assert.AreEqual(33f, yaw);
        }
    }
}
