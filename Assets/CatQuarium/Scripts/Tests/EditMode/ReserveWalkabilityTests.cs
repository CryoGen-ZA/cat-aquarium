using System;
using CatQuarium.Editor.Water;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    /// <summary>
    /// The nature reserve can be walked without following a trail: the dam, both river banks, the reservoir shore and the
    /// beach each connect end to end under the character's own rules (slope, wading depth, tree and rock colliders).
    /// </summary>
    public class ReserveWalkabilityTests
    {
        private const ReserveWalkability.Body Reservoir = ReserveWalkability.Body.Reservoir;
        private const ReserveWalkability.Body River = ReserveWalkability.Body.River;
        private const ReserveWalkability.Body Ocean = ReserveWalkability.Body.Ocean;

        private ReserveWalkability _world;
        private Vector2Int _gate;

        [OneTimeSetUp]
        public void LoadReserve()
        {
            _world = ReserveWalkability.Load();
            Assert.That(_world.TryNearestWalkable(399f, 236f, 6f, out _gate), "the gate track is walkable");
        }

        private Vector2Int Near(float x, float z, float radius, Func<Vector2Int, bool> allow = null)
        {
            Assert.That(_world.TryNearestWalkable(x, z, radius, out Vector2Int cell, allow), Is.True, $"nothing walkable near ({x}, {z})");
            return cell;
        }

        [Test]
        public void NoWalkableGroundIsSealedOffFromTheGate()
        {
            bool[,] reach = _world.Flood(new[] { _gate });
            int walkable = 0, reached = 0;
            for (int j = 0; j < _world.Size; j++)
            {
                for (int i = 0; i < _world.Size; i++)
                {
                    if (_world.IsWalkable(new Vector2Int(i, j)))
                    {
                        walkable++;
                        reached += reach[i, j] ? 1 : 0;
                    }
                }
            }

            Assert.That(reached, Is.GreaterThanOrEqualTo(walkable * 0.999f), $"{walkable - reached} of {walkable} cells are cut off");
        }

        [Test]
        public void TheDamCrestCanBeWalkedFromEndToEnd()
        {
            // the crest runs along z 255-265; the spillway notch in the middle is a shallow ford
            Func<Vector2Int, bool> band = c =>
            {
                Vector2 p = _world.WorldOf(c);
                return p.y >= 250f && p.y <= 272f && p.x >= 140f && p.x <= 235f;
            };
            Vector2Int west = Near(170f, 259f, 6f, band), east = Near(214f, 259.5f, 6f, band);
            bool[,] reach = _world.Flood(new[] { west }, band);

            Assert.That(reach[east.x, east.y], Is.True);
        }

        [TestCase(true, 192f, 169f)]
        [TestCase(false, 207f, 204f)]
        public void EachRiverBankCanBeWalkedFromTheDamToTheSea(bool westBank, float topX, float bottomX)
        {
            // the banks are kept apart: no wet river cell, and nothing above the spillway lip or below the estuary
            bool[,] strip = _world.Shore(River, 8f);
            Func<Vector2Int, bool> bank = c =>
            {
                float z = _world.WorldOf(c).y;
                return strip[c.x, c.y] && z >= 112f && z <= 262f && _world.Depth(c, River) <= 0.02f;
            };
            Vector2Int top = Near(topX, 250f, 6f, bank), bottom = Near(bottomX, 114f, 6f, bank);
            bool[,] reach = _world.Flood(new[] { top }, bank);

            Assert.That(reach[bottom.x, bottom.y], Is.True, westBank ? "west bank" : "east bank");
        }

        [Test]
        public void TheTwoRiverBanksAreSeparatedByWaterAlongTheRiver()
        {
            bool[,] strip = _world.Shore(River, 8f);
            Func<Vector2Int, bool> bank = c =>
            {
                float z = _world.WorldOf(c).y;
                return strip[c.x, c.y] && z >= 112f && z <= 262f && _world.Depth(c, River) <= 0.02f;
            };
            bool[,] fromWest = _world.Flood(new[] { Near(192f, 250f, 6f, bank) }, bank);
            Vector2Int eastTop = Near(207f, 250f, 6f, bank);

            Assert.That(fromWest[eastTop.x, eastTop.y], Is.False, "the river should divide its banks; crossing is at the ford or the bridge");
        }

        [Test]
        public void TheFordCanBeWadedAcrossTheRiver()
        {
            Vector2Int ford = _world.CellOf(200.8f, 143f);
            Assert.That(_world.Depth(ford), Is.LessThanOrEqualTo(ReserveWalkability.MaxWade - ReserveWalkability.WadeMargin), "the ford is wadeable");

            Func<Vector2Int, bool> corridor = c =>
            {
                Vector2 p = _world.WorldOf(c);
                return Mathf.Abs(p.y - 143f) <= 4f && p.x >= 186f && p.x <= 216f;
            };
            Vector2Int west = Near(188f, 143f, 4f, corridor), east = Near(214f, 143f, 4f, corridor);
            bool[,] reach = _world.Flood(new[] { west }, corridor);

            Assert.That(reach[east.x, east.y], Is.True);
        }

        [Test]
        public void TheReservoirShoreCanBeWalkedAllTheWayRound()
        {
            bool[,] strip = _world.Shore(Reservoir, 8f);
            Func<Vector2Int, bool> shore = c => strip[c.x, c.y];
            bool[,] reach = _world.Flood(new[] { Near(180f, 258f, 8f, shore) }, shore);
            int cells = 0, reached = 0;
            for (int j = 0; j < _world.Size; j++)
            {
                for (int i = 0; i < _world.Size; i++)
                {
                    if (strip[i, j] && _world.IsWalkable(new Vector2Int(i, j)))
                    {
                        cells++;
                        reached += reach[i, j] ? 1 : 0;
                    }
                }
            }

            Assert.That(cells, Is.GreaterThan(1000));
            Assert.That(reached, Is.GreaterThanOrEqualTo(cells * 0.98f), $"{cells - reached} of {cells} shore cells are cut off");
        }

        [Test]
        public void TheBeachRunsUnbrokenAcrossTheRiverMouth()
        {
            bool[,] strip = _world.Shore(Ocean, 30f);
            Func<Vector2Int, bool> beach = c => strip[c.x, c.y] && _world.Ground(c) > 11f;
            Vector2Int west = Near(40f, 106f, 15f, beach), east = Near(560f, 106f, 15f, beach);
            bool[,] reach = _world.Flood(new[] { west }, beach);

            Assert.That(reach[east.x, east.y], Is.True);
        }

        [Test]
        public void TheRiverNeverRunsUphill()
        {
            float lowest = float.NaN;
            for (int j = _world.CellOf(0f, 270f).y; j >= _world.CellOf(0f, 100f).y; j--)
            {
                float top = float.NaN;
                for (int i = 0; i < _world.Size; i++)
                {
                    float y = _world.Surface(new Vector2Int(i, j), River);
                    top = float.IsNaN(y) ? top : float.IsNaN(top) ? y : Mathf.Max(top, y);
                }

                if (float.IsNaN(top))
                {
                    continue;
                }

                Assert.That(float.IsNaN(lowest) || top <= lowest + 0.05f, Is.True, $"the river surface rises to {top:F2} m at z={j * _world.Cell:F0}, above {lowest:F2} m upstream of it");
                lowest = float.IsNaN(lowest) ? top : Mathf.Min(lowest, top);
            }
        }
    }
}
