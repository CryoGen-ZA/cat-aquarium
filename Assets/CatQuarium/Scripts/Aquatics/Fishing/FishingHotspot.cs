using CatQuarium.Environment.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Aquatics.Fishing
{
    /// Rewards locked in at splashdown. A golden centre earns both bonuses.
    [System.Flags]
    public enum HotspotHit : byte
    {
        None = 0,
        Ring = 1,
        Centre = 2,
        Golden = 4
    }

    /// A shared patch on one water surface. Zero water means no active patch.
    public struct FishingHotspot
    {
        internal const float CentreRatio = 0.4f;

        /// World position at the surface.
        public Vector3 Position;
        /// Which water the cast must land in.
        public WaterType Water;
        /// Whether mutation odds are increased.
        public bool Golden;

        /// Scores the horizontal landing distance, independent of the surface swell.
        public HotspotHit Score(Vector3 point, WaterType water, float radius)
        {
            if (Water == 0 || Water != water) return HotspotHit.None;

            Vector3 offset = point - Position;
            offset.y = 0f;
            float square = offset.sqrMagnitude;
            if (square > radius * radius) return HotspotHit.None;

            HotspotHit hit = HotspotHit.Ring;
            if (square <= radius * radius * CentreRatio * CentreRatio)
            {
                hit |= HotspotHit.Centre;
            }

            return Golden ? hit | HotspotHit.Golden : hit;
        }
    }

    // Two steady boundaries and an expanding wave, all sharing the rod's unlit line material.
    internal sealed class RippleView
    {
        private const int Segments = 48;
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private readonly GameObject _root = new GameObject("Fishing ripples");
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly LineRenderer[] _rings = new LineRenderer[3];

        internal RippleView(Material material)
        {
            for (int i = 0; i < _rings.Length; i++)
            {
                LineRenderer ring = new GameObject("Ring").AddComponent<LineRenderer>();
                ring.transform.SetParent(_root.transform, false);
                ring.sharedMaterial = material;
                ring.useWorldSpace = false;
                ring.shadowCastingMode = ShadowCastingMode.Off;
                ring.receiveShadows = false;
                ring.loop = true;
                ring.positionCount = Segments;
                ring.widthMultiplier = i == 2 ? 0.025f : 0.055f;
                for (int j = 0; j < Segments; j++)
                {
                    float angle = j * (2f * Mathf.PI / Segments);
                    ring.SetPosition(j, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
                }

                _rings[i] = ring;
            }
        }

        internal void Show(FishingHotspot spot, float radius)
        {
            _root.SetActive(spot.Water != 0);
            if (spot.Water == 0) return;

            _root.transform.position = spot.Position + Vector3.up * 0.08f;
            _rings[0].transform.localScale = Vector3.one * radius;
            _rings[1].transform.localScale = Vector3.one * (radius * FishingHotspot.CentreRatio);
            _block.SetColor(BaseColour, spot.Golden ? new Color(1f, 0.72f, 0.07f) : new Color(0.5f, 1f, 1f));
            foreach (LineRenderer ring in _rings)
            {
                ring.SetPropertyBlock(_block);
            }
        }

        internal void Animate(float radius)
        {
            _rings[2].transform.localScale = Vector3.one * (radius * Mathf.Repeat(Time.time * 0.6f, 1f));
        }

        internal void Dispose()
        {
            Object.Destroy(_root);
        }
    }
}
