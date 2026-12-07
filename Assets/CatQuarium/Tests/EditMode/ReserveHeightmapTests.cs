using CatQuarium.World;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class ReserveHeightmapTests
    {
        private ReserveTerrainSO _settings;
        private ReserveHeightmap _heightmap;
        private TownSO _town;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<ReserveTerrainSO>();
            _town = ScriptableObject.CreateInstance<TownSO>();
            _heightmap = new ReserveHeightmap(_settings, _town);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_town);
        }

        [Test]
        public void RiverRunsDownhillFromLakeToSea()
        {
            int last = _heightmap.RiverPath.Count - 1;
            Assert.AreEqual(_settings.LakeLevel, _heightmap.RiverSurfaceAtPoint(_heightmap.RiverOutletIndex), 0.001f);
            Assert.AreEqual(_settings.SeaLevel, _heightmap.RiverSurfaceAtPoint(last), 0.001f);
            for (int i = 1; i <= last; i++)
            {
                Assert.LessOrEqual(_heightmap.RiverSurfaceAtPoint(i), _heightmap.RiverSurfaceAtPoint(i - 1));
            }
        }

        [Test]
        public void RiverBedIsBelowItsSurfaceAlongItsWholeLength()
        {
            for (int i = 0; i < _heightmap.RiverPath.Count; i++)
            {
                Vector2 point = _heightmap.RiverPath[i];
                float ground = _heightmap.GroundHeight(point.x, point.y);
                Assert.Less(ground, _heightmap.RiverSurfaceAtPoint(i) - 1f, $"At {point}");
            }
        }

        [Test]
        public void LakeIsDeepInTheMiddleAndHeldInByItsBank()
        {
            Vector2 centre = _settings.LakeCentre;
            Assert.Less(_heightmap.GroundHeight(centre.x, centre.y), _settings.LakeLevel - 4f);

            // Skips the side where the river flows out.
            for (float angle = 0f; angle < 360f; angle += 10f)
            {
                Vector2 direction = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
                if (Vector2.Angle(direction, _settings.RiverPoints[0] - centre) < 25f) continue;

                Vector2 shore = centre + direction * (_settings.LakeRadius + 2f);
                Assert.Greater(_heightmap.GroundHeight(shore.x, shore.y), _settings.LakeLevel, $"At {angle} degrees");
            }
        }

        [Test]
        public void TownGroundIsLevelAndAboveTheSea()
        {
            Assert.Greater(_town.GroundLevel, _settings.SeaLevel);
            for (float angle = 0f; angle < 360f; angle += 15f)
            {
                Vector2 direction = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
                for (float distance = 0f; distance <= _town.FlatRadius; distance += 5f)
                {
                    Vector2 point = _town.Centre + direction * distance;
                    Assert.AreEqual(_town.GroundLevel, _heightmap.GroundHeight(point.x, point.y), 0.001f, $"{point}");
                }
            }
        }

        [Test]
        public void PathToTheLakeStaysDryAndWalkable()
        {
            const float step = 1f;
            const float maxSlopeDegrees = 35f;
            float maxRise = step * Mathf.Tan(maxSlopeDegrees * Mathf.Deg2Rad);
            Vector2[] path = _town.PathPoints;
            for (int i = 1; i < path.Length; i++)
            {
                float length = Vector2.Distance(path[i - 1], path[i]);
                float previous = _heightmap.GroundHeight(path[i - 1].x, path[i - 1].y);
                for (float along = step; along <= length; along += step)
                {
                    Vector2 point = Vector2.Lerp(path[i - 1], path[i], along / length);
                    float ground = _heightmap.GroundHeight(point.x, point.y);
                    Assert.Less(Mathf.Abs(ground - previous), maxRise, $"Too steep at {point}");
                    Assert.Greater(Vector2.Distance(point, _settings.LakeCentre), _settings.LakeRadius, $"{point}");
                    Assert.Greater(ground, _settings.SeaLevel, $"{point}");
                    previous = ground;
                }
            }

            float lakeGap = Vector2.Distance(path[path.Length - 1], _settings.LakeCentre) - _settings.LakeRadius;
            Assert.Less(lakeGap, 8f, "The path should reach the lake shore.");
        }

        [Test]
        public void SouthIsOceanAndNorthIsLand()
        {
            Assert.Less(_heightmap.GroundHeight(50f, 10f), _settings.SeaLevel - 3f);
            Assert.Greater(_heightmap.GroundHeight(50f, 350f), _settings.SeaLevel + 3f);
        }
    }
}
