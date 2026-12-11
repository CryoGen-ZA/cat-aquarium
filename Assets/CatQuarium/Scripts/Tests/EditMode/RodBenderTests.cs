using System.Reflection;
using CatQuarium.Aquatics.Fishing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class RodBenderTests
    {
        private const string VisualPath = "Assets/CatQuarium/Content/Aquatics/Fishing/Prefabs/FishingRodVisual.prefab";
        private const float Settled = 10f;
        private const float MaxBend = 90f;
        private const float HeldPitch = 66f;
        private const float AimToleranceDegrees = 3f;

        private const float Reach = 0.12f;
        private const float Turn = 12f;
        private const float Follow = 0.1f;

        private GameObject _root;
        private Transform _view;
        private Transform _visual;
        private RodBender _bender;
        private Transform _lastBone;
        private Vector3 _restTip;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualPath);
            Assert.IsNotNull(prefab, "Run Cat-Quarium > Build Fishing Rod first.");
            _view = new GameObject("View").transform;
            _view.SetParent(_root.transform, false);
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _root.transform);
            _visual = visual.transform;
            // Held like the player's rod, pointing forward and up, as in Player.prefab.
            visual.transform.localRotation = Quaternion.Euler(HeldPitch, 0f, 0f);
            _bender = visual.GetComponent<RodBender>();
            // Awake does not run on an object created in edit mode, and it stores the resting pose.
            typeof(RodBender).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_bender, null);
            _lastBone = _bender.Tip.parent;
            _restTip = _bender.Tip.position;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        // Positions in front of the rod, all inside what a 90 degree bend can reach.
        private static readonly Vector3[] Targets =
        {
            new Vector3(3f, 0.5f, 3f),
            new Vector3(-3f, 0.5f, 3f),
            new Vector3(0f, 3f, 3f),
            new Vector3(0f, -1f, 4f),
            new Vector3(0.5f, 0.2f, 12f),
            new Vector3(0.4f, -0.2f, 2.5f),
            new Vector3(-0.6f, -0.8f, 2f),
        };

        [TestCaseSource(nameof(Targets))]
        public void TheTipPointsAtTheTarget(Vector3 target)
        {
            _bender.Aim(target, MaxBend, Settled);

            Assert.Less(AngleToTarget(target), AimToleranceDegrees);
        }

        [Test]
        public void TheTipKeepsPointingAsTheTargetMoves()
        {
            for (int i = 0; i < 60; i++)
            {
                Vector3 target = new Vector3(Mathf.Sin(i * 0.2f) * 4f, 0.3f, 5f + Mathf.Cos(i * 0.2f) * 2f);
                _bender.Aim(target, MaxBend, Settled);

                Assert.Less(AngleToTarget(target), AimToleranceDegrees, $"step {i}");
            }
        }

        [Test]
        public void TheBendStopsAtTheLimit()
        {
            Vector3 behind = _root.transform.position + new Vector3(0f, 0f, -3f);
            const float limit = 40f;
            _bender.Aim(behind, limit, Settled);

            float bend = Vector3.Angle(_root.transform.TransformDirection(Quaternion.Euler(HeldPitch, 0f, 0f)
                                                                       * Vector3.up), TipTangent());
            Assert.LessOrEqual(bend, limit + 0.5f);
        }

        [Test]
        public void ARodAimedAtSomethingBendsAwayFromRest()
        {
            _bender.Aim(new Vector3(3f, 0.5f, 3f), MaxBend, Settled);

            Assert.Greater((_bender.Tip.position - _restTip).magnitude, 0.05f);
        }

        [Test]
        public void RelaxingReturnsTheRodToRest()
        {
            _bender.Aim(new Vector3(3f, 0.5f, 3f), MaxBend, Settled);
            _bender.Relax(Settled);
            _bender.Relax(Settled);

            Assert.AreEqual(0f, (_bender.Tip.position - _restTip).magnitude, 0.001f);
        }

        // The base of the rod, and the way it points, as seen from the camera.
        private Vector3 BasePosition()
        {
            return _view.InverseTransformPoint(_visual.position);
        }

        private Vector3 RodDirection()
        {
            return _view.InverseTransformDirection(_visual.TransformDirection(Vector3.up));
        }

        [Test]
        public void HoldingRightPullsAndTurnsTheRodRight()
        {
            Vector3 position = BasePosition();
            Vector3 direction = RodDirection();
            _bender.Hold(_view, Vector2.right, Reach, Turn, Follow, Settled);

            Assert.AreEqual(Reach, (BasePosition() - position).x, 0.001f);
            Assert.Greater(RodDirection().x, direction.x + 0.05f);
        }

        [Test]
        public void HoldingLeftPullsAndTurnsTheRodLeft()
        {
            Vector3 position = BasePosition();
            Vector3 direction = RodDirection();
            _bender.Hold(_view, Vector2.left, Reach, Turn, Follow, Settled);

            Assert.AreEqual(-Reach, (BasePosition() - position).x, 0.001f);
            Assert.Less(RodDirection().x, direction.x - 0.05f);
        }

        [Test]
        public void HoldingUpPullsAndTipsTheRodUp()
        {
            Vector3 position = BasePosition();
            Vector3 direction = RodDirection();
            _bender.Hold(_view, Vector2.up, Reach, Turn, Follow, Settled);

            Assert.AreEqual(Reach, (BasePosition() - position).y, 0.001f);
            Assert.Greater(RodDirection().y, direction.y + 0.05f);
        }

        [Test]
        public void HoldingDownPullsAndTipsTheRodDown()
        {
            Vector3 position = BasePosition();
            Vector3 direction = RodDirection();
            _bender.Hold(_view, Vector2.down, Reach, Turn, Follow, Settled);

            Assert.AreEqual(-Reach, (BasePosition() - position).y, 0.001f);
            Assert.Less(RodDirection().y, direction.y - 0.05f);
        }

        [Test]
        public void ASmallerInputMovesTheBaseLess()
        {
            Vector3 position = BasePosition();
            _bender.Hold(_view, Vector2.right * 0.4f, Reach, Turn, Follow, Settled);

            Assert.AreEqual(Reach * 0.4f, (BasePosition() - position).x, 0.001f);
        }

        [Test]
        public void LettingGoReturnsTheBaseToRest()
        {
            Vector3 position = BasePosition();
            Vector3 direction = RodDirection();
            _bender.Hold(_view, Vector2.right, Reach, Turn, Follow, Settled);
            _bender.Hold(_view, Vector2.zero, Reach, Turn, Follow, Settled);
            _bender.Hold(_view, Vector2.zero, Reach, Turn, Follow, Settled);

            Assert.AreEqual(0f, (BasePosition() - position).magnitude, 0.0001f);
            Assert.AreEqual(0f, (RodDirection() - direction).magnitude, 0.0001f);
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        public void TheTipStillPointsAtTheTargetWhileTheBaseMoves(float x, float y)
        {
            Vector3 target = new Vector3(2f, 0.5f, 5f);
            _bender.Hold(_view, new Vector2(x, y), Reach, Turn, Follow, Settled);
            _bender.Aim(target, MaxBend, Settled);

            Assert.Less(AngleToTarget(target), AimToleranceDegrees);
        }

        private Vector3 TipTangent()
        {
            return _lastBone.TransformDirection(Vector3.up);
        }

        private float AngleToTarget(Vector3 target)
        {
            return Vector3.Angle(TipTangent(), target - _bender.Tip.position);
        }
    }
}
