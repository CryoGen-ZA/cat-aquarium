using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.World
{
    /// Ground and river heights of a reserve, derived only from its settings.
    public class ReserveHeightmap
    {
        /// How far the lake's water surface reaches past its bed, hiding the edge inside the bank.
        public const float LakeSurfaceMargin = 1f;

        private const int StepsPerRiverSection = 12;

        private readonly ReserveTerrainSO _settings;
        private readonly TownSO _town;
        private readonly Vector2[] _river;
        private readonly float[] _riverLengths;

        /// <param name="settings">Shape of the reserve.</param>
        /// <param name="town">Optional town whose ground is levelled.</param>
        public ReserveHeightmap(ReserveTerrainSO settings, TownSO town = null)
        {
            _settings = settings;
            _town = town;
            _river = Smooth(settings.RiverPoints);
            RiverOutletIndex = MoveOntoLakeEdge(_river);

            _riverLengths = new float[_river.Length];
            for (int i = 1; i < _river.Length; i++)
            {
                _riverLengths[i] = _riverLengths[i - 1] + Vector2.Distance(_river[i - 1], _river[i]);
            }
        }

        /// Centre line of the river: a smooth curve through the control points.
        public IReadOnlyList<Vector2> RiverPath => _river;

        /// Index in <see cref="RiverPath"/> where the river leaves the lake.
        public int RiverOutletIndex { get; }

        /// Water surface height of the river at a point of <see cref="RiverPath"/>.
        public float RiverSurfaceAtPoint(int index)
        {
            return RiverSurface(_riverLengths[index]);
        }

        /// Ground height in metres at a terrain position.
        public float GroundHeight(float x, float z)
        {
            Vector2 position = new Vector2(x, z);
            float ground = LevelTown(position, NaturalHeight(x, z));

            float lakeDistance = Vector2.Distance(position, _settings.LakeCentre);
            float riverDistance = DistanceToRiver(position, out float riverSurface);
            float halfRiver = _settings.RiverWidth * 0.5f;

            // Banks are raised before carving so that one water body's bank never fills in another's bed.
            ground = ApplyBank(ground, lakeDistance - _settings.LakeRadius, _settings.LakeLevel);
            ground = ApplyBank(ground, riverDistance - halfRiver, riverSurface);

            bool inLake = lakeDistance < _settings.LakeRadius;
            if (inLake)
            {
                ground = Bed(_settings.LakeLevel, _settings.LakeDepth, lakeDistance / _settings.LakeRadius);
            }

            if (riverDistance < halfRiver)
            {
                float bed = Bed(riverSurface, _settings.RiverDepth, riverDistance / halfRiver);
                // The river never raises the lake bed or the sea floor.
                bool keepLower = inLake || ground < _settings.SeaLevel;
                ground = keepLower ? Mathf.Min(ground, bed) : bed;
            }

            return Mathf.Clamp(ground, 0f, _settings.Height);
        }

        private static float Bed(float surface, float depth, float normalisedDistance)
        {
            return surface - depth * (1f - normalisedDistance * normalisedDistance);
        }

        private float ApplyBank(float ground, float distanceFromShore, float surface)
        {
            // Ground already under the sea is left alone so rivers do not build walls into the ocean.
            if (distanceFromShore < 0f || ground < _settings.SeaLevel) return ground;

            float top = surface + _settings.BankHeight;
            if (distanceFromShore < _settings.RimWidth)
            {
                return Mathf.Lerp(surface, top, distanceFromShore / _settings.RimWidth);
            }

            float blend = (distanceFromShore - _settings.RimWidth) / _settings.BankBlendWidth;
            return Mathf.SmoothStep(top, ground, blend);
        }

        private float LevelTown(Vector2 position, float ground)
        {
            if (_town == null) return ground;

            float outside = Vector2.Distance(position, _town.Centre) - _town.FlatRadius;
            return Mathf.SmoothStep(_town.GroundLevel, ground, outside / _town.BlendWidth);
        }

        private float NaturalHeight(float x, float z)
        {
            float seed = _settings.Seed * 13.37f;
            float wobble = (Mathf.PerlinNoise(x * 0.015f + seed, seed) - 0.5f) * 2f * _settings.CoastWobble;
            float inland = z - (_settings.CoastZ + wobble);
            if (inland < 0f)
            {
                return _settings.SeaLevel - Mathf.Min(-inland * _settings.SeabedSlope, _settings.MaxSeaDepth);
            }

            float scale = _settings.HillScale;
            float noise = Mathf.Clamp01(Mathf.PerlinNoise(x * scale + seed, z * scale + seed));
            float hillAmount = Mathf.SmoothStep(0f, 1f, (inland - _settings.HillStartDistance) / 100f);
            return _settings.SeaLevel + inland * _settings.InlandSlope + noise * _settings.HillHeight * hillAmount;
        }

        // Catmull-Rom, with the end points repeated so the curve reaches them.
        private static Vector2[] Smooth(Vector2[] points)
        {
            int last = points.Length - 1;
            Vector2[] path = new Vector2[last * StepsPerRiverSection + 1];
            for (int i = 0; i < path.Length; i++)
            {
                int section = Mathf.Min(i / StepsPerRiverSection, last - 1);
                float t = (i - section * StepsPerRiverSection) / (float)StepsPerRiverSection;
                Vector2 a = points[Mathf.Max(section - 1, 0)];
                Vector2 b = points[section];
                Vector2 c = points[section + 1];
                Vector2 d = points[Mathf.Min(section + 2, last)];
                path[i] = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t)
                                  + (3f * b - a - 3f * c + d) * (t * t * t));
            }

            return path;
        }

        // Puts a path point exactly on the edge of the lake surface so the two water meshes meet without overlapping.
        private int MoveOntoLakeEdge(Vector2[] path)
        {
            float edge = _settings.LakeRadius + LakeSurfaceMargin;
            for (int i = 1; i < path.Length; i++)
            {
                float outer = Vector2.Distance(path[i], _settings.LakeCentre);
                if (outer < edge) continue;

                float inner = Vector2.Distance(path[i - 1], _settings.LakeCentre);
                path[i - 1] = Vector2.Lerp(path[i - 1], path[i], Mathf.InverseLerp(inner, outer, edge));
                return i - 1;
            }

            return 0;
        }

        private float RiverSurface(float lengthAlongRiver)
        {
            // Level with the lake up to the outlet, then falling to the sea.
            float t = Mathf.InverseLerp(_riverLengths[RiverOutletIndex], _riverLengths[_riverLengths.Length - 1],
                lengthAlongRiver);
            return Mathf.Lerp(_settings.LakeLevel, _settings.SeaLevel, t);
        }

        private float DistanceToRiver(Vector2 position, out float surface)
        {
            float sqr = Polyline.SqrDistance(_river, position, out int segment, out float t);
            surface = RiverSurface(Mathf.Lerp(_riverLengths[segment - 1], _riverLengths[segment], t));
            return Mathf.Sqrt(sqr);
        }
    }
}
