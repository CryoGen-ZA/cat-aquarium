using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Shows a tank's fish as simple swimming shapes.
    public class TankFishView : MonoBehaviour
    {
        private const float FishLength = 0.09f;
        private const float SwimSpeed = 0.7f;
        private const float WallGap = 0.12f;
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly Color Murk = new Color(0.35f, 0.33f, 0.1f, 0.7f);

        [SerializeField] private FishTank tank;
        [Tooltip("One metre long along X; copied for each fish.")]
        [SerializeField] private Transform template;
        [SerializeField] private Renderer water;
        [Tooltip("Where fish swim, if not the whole of the tank's size: width, height and depth from this object up.")]
        [SerializeField] private Vector3 swimArea;

        private readonly List<Transform> _fish = new List<Transform>();
        private MaterialPropertyBlock _properties;
        private int _shown;

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            template.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            tank.Changed += Refresh;
            Refresh();
        }

        private void Update()
        {
            Vector3 size = swimArea == Vector3.zero ? tank.Tank.Size : swimArea;
            float halfWidth = size.x * (0.5f - WallGap);
            float halfDepth = size.z * (0.5f - WallGap);
            for (int i = 0; i < _shown; i++)
            {
                // Offsets by an irrational-looking step keep fish from moving in lockstep.
                float phase = i * 2.4f;
                float angle = Time.time * SwimSpeed + phase;
                float height = size.y * (0.25f + 0.5f * Mathf.Repeat(i * 0.37f, 1f));
                Transform fish = _fish[i];
                fish.localPosition = new Vector3(Mathf.Sin(angle) * halfWidth, height,
                    Mathf.Sin(angle * 0.6f + phase) * halfDepth);
                fish.localRotation = Quaternion.Euler(0f, Mathf.Cos(angle) >= 0f ? 0f : 180f, 0f);
            }
        }

        private void OnDisable()
        {
            tank.Changed -= Refresh;
        }

        private void Refresh()
        {
            _properties.SetColor(BaseColour, Color.Lerp(water.sharedMaterial.GetColor(BaseColour), Murk, tank.Dirt));
            water.SetPropertyBlock(_properties);

            _shown = tank.Contents.Count;
            while (_fish.Count < _shown)
            {
                _fish.Add(Instantiate(template, transform));
            }

            for (int i = 0; i < _fish.Count; i++)
            {
                _fish[i].gameObject.SetActive(i < _shown);
                if (i < _shown)
                {
                    Dress(_fish[i], tank.Contents[i]);
                }
            }
        }

        private void Dress(Transform fish, FishCatch fishCatch)
        {
            fish.localScale = Vector3.one * FishLength;
            FishSO species = fishCatch.Species;
            _properties.SetColor(BaseColour, fishCatch.Mutated ? species.MutantColour : species.Colour);
            foreach (Renderer part in fish.GetComponentsInChildren<Renderer>(true))
            {
                part.SetPropertyBlock(_properties);
            }
        }
    }
}
