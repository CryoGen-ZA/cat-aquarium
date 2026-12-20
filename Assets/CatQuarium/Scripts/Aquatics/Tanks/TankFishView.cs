using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Shows a tank's fish swimming: as their species' model, or as simple shapes if it has none.
    public class TankFishView : MonoBehaviour
    {
        private const float FishLength = 0.09f;
        // The template's body and tail together come to a little over a metre.
        private const float ModelLength = 1.2f;
        // Extra tail beats at the height of a sprint, in radians per second.
        private const float SprintBeat = 16f;
        private const float WallGap = 0.12f;
        // The depth wave runs at 0.6 of the width wave, so the path closes after five turns of the first.
        private const float FullLoop = Mathf.PI * 10f;
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int SwimPhase = Shader.PropertyToID("_SwimPhase");

        [SerializeField] private FishTank tank;
        [Tooltip("One metre long along X; copied for each fish.")]
        [SerializeField] private Transform template;
        [Tooltip("Where fish swim, if not the whole of the tank's size: width, height and depth from this object up.")]
        [SerializeField] private Vector3 swimArea;

        private readonly List<Transform> _fish = new List<Transform>();
        // How far round its loop each fish is, and how far ahead its tail has beaten by sprinting.
        private readonly List<float> _angles = new List<float>();
        private readonly List<float> _beats = new List<float>();
        private MaterialPropertyBlock _properties;
        private int _shown;
        private int _startled = -1;

        // Local to the player moving a net through this tank.
        internal int AimNet(Camera view, Vector2 point, float radius)
        {
            float closest = radius * radius;
            int target = -1;
            for (int i = 0; i < _shown; i++)
            {
                Vector3 screen = view.WorldToScreenPoint(_fish[i].position);
                float distance = ((Vector2)screen - point).sqrMagnitude;
                if (screen.z <= 0f || distance > closest) continue;

                closest = distance;
                target = i;
            }

            _startled = target;
            return target;
        }

        internal void LiftNet()
        {
            _startled = -1;
        }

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
            FishSwimming swimming = tank.Fishing.Swimming;
            for (int i = 0; i < _shown; i++)
            {
                // Offsets by an irrational-looking step keep fish from moving in lockstep.
                float phase = i * 2.4f;
                float sprint = swimming.Sprint(Time.time, i);
                if (i == _startled)
                {
                    FishSO species = tank.Contents[i].Species;
                    sprint = Mathf.Max(sprint, Mathf.Clamp01(species.Strength / (1f + species.Strength)));
                }
                _angles[i] = Mathf.Repeat(_angles[i] + swimming.Speed(sprint) * Time.deltaTime, FullLoop);
                float angle = _angles[i];
                Beat(i, sprint);
                float height = size.y * (0.25f + 0.5f * Mathf.Repeat(i * 0.37f, 1f));
                Transform fish = _fish[i];
                fish.localPosition = new Vector3(Mathf.Sin(angle) * halfWidth, height,
                    Mathf.Sin(angle * 0.6f + phase) * halfDepth);
                fish.localRotation = Quaternion.Euler(0f, Mathf.Cos(angle) >= 0f ? 0f : 180f, 0f);
            }
        }

        private void Beat(int index, float sprint)
        {
            Transform model = _fish[index].Find(FishLook.ModelName);
            if (model == null || !model.gameObject.activeSelf) return;

            _beats[index] = Mathf.Repeat(_beats[index] + sprint * SprintBeat * Time.deltaTime, Mathf.PI * 2f);
            Renderer body = model.GetComponent<Renderer>();
            body.GetPropertyBlock(_properties);
            _properties.SetFloat(SwimPhase, _beats[index]);
            body.SetPropertyBlock(_properties);
        }

        private void OnDisable()
        {
            tank.Changed -= Refresh;
        }

        private void Refresh()
        {
            _shown = tank.Contents.Count;
            while (_fish.Count < _shown)
            {
                // Spread around the loop to start with.
                _angles.Add(_fish.Count * 2.4f);
                _beats.Add(0f);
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
            fish.localScale = Vector3.one * (FishLength * fishCatch.Species.Size);
            FishLook.Dress(fish, fishCatch.Species, fishCatch.Mutated, ModelLength, _properties);
        }
    }
}
