using System;
using System.Collections.Generic;
using CatQuarium.World;
using UnityEngine;

namespace CatQuarium.Fishing
{
    /// Tuning for casting, biting and reeling. Tension and progress both run from 0 to 1.
    [CreateAssetMenu(menuName = "Cat-Quarium/Fishing", fileName = "Fishing")]
    public class FishingSO : ScriptableObject
    {
        [Header("Cast")]
        [SerializeField] private float minCastSpeed = 6f;
        [SerializeField] private float maxCastSpeed = 18f;
        [SerializeField] private float chargeTime = 1.2f;
        [SerializeField] private float castLift = 3f;
        [SerializeField] private float castGravity = 12f;
        [SerializeField] private float maxLineLength = 40f;

        [Header("Bite")]
        [SerializeField] private Vector2 biteDelay = new Vector2(2f, 7f);
        [SerializeField] private float hookWindow = 1f;

        [Header("Reel")]
        [SerializeField] private float startTension = 0.3f;
        [SerializeField] private float startProgress = 0.15f;
        [SerializeField] private float reelRate = 0.18f;
        [Tooltip("Share of the reel rate kept while the fish is pulling.")]
        [SerializeField] private float pullingReelFactor = 0.35f;
        [Tooltip("Progress lost per second while the fish pulls and the reel is idle.")]
        [SerializeField] private float escapeRate = 0.06f;
        [SerializeField] private float tensionRise = 0.35f;
        [SerializeField] private float pullTensionMultiplier = 2f;
        [SerializeField] private float tensionFall = 0.6f;
        [SerializeField] private float slackTension = 0.05f;
        [SerializeField] private float slackTimeLimit = 2.5f;
        [SerializeField] private Vector2 pullDuration = new Vector2(0.6f, 1.5f);
        [SerializeField] private Vector2 restDuration = new Vector2(1f, 2.5f);

        [Header("Fish")]
        [Tooltip("Species that can grow longer than this never bite.")]
        [SerializeField] private float maxAquariumLengthCm = 15f;
        [SerializeField] private int bucketCapacity = 20;
        [SerializeField] private FishSO[] fish = Array.Empty<FishSO>();

        public float MinCastSpeed => minCastSpeed;
        public float MaxCastSpeed => maxCastSpeed;
        public float ChargeTime => chargeTime;
        public float CastLift => castLift;
        public float CastGravity => castGravity;
        public float MaxLineLength => maxLineLength;
        public Vector2 BiteDelay => biteDelay;
        public float HookWindow => hookWindow;
        public float StartTension => startTension;
        public float StartProgress => startProgress;
        public float ReelRate => reelRate;
        public float PullingReelFactor => pullingReelFactor;
        public float EscapeRate => escapeRate;
        public float TensionRise => tensionRise;
        public float PullTensionMultiplier => pullTensionMultiplier;
        public float TensionFall => tensionFall;
        public float SlackTension => slackTension;
        public float SlackTimeLimit => slackTimeLimit;
        public Vector2 PullDuration => pullDuration;
        public Vector2 RestDuration => restDuration;

        public float MaxAquariumLengthCm => maxAquariumLengthCm;
        public int BucketCapacity => bucketCapacity;
        public IReadOnlyList<FishSO> Fish => fish;

        /// Position of a species in <see cref="Fish"/>, or -1.
        public int IndexOf(FishSO species)
        {
            return Array.IndexOf(fish, species);
        }

        /// <summary>
        /// Picks an aquarium-sized fish living in the given water, weighted by rarity.
        /// </summary>
        /// <param name="water">The water the line is in.</param>
        /// <param name="roll">Random value from 0 to 1.</param>
        /// <returns>The fish, or null if nothing lives in that water.</returns>
        public FishSO PickFish(WaterType water, float roll)
        {
            float total = 0f;
            foreach (FishSO candidate in fish)
            {
                if (CanBite(candidate, water))
                {
                    total += candidate.RarityWeight;
                }
            }

            float remaining = roll * total;
            FishSO picked = null;
            foreach (FishSO candidate in fish)
            {
                if (!CanBite(candidate, water)) continue;

                picked = candidate;
                remaining -= candidate.RarityWeight;
                if (remaining < 0f) break;
            }

            return picked;
        }

        private bool CanBite(FishSO candidate, WaterType water)
        {
            return candidate != null && candidate.Water == water && FitsAquarium(candidate);
        }

        private bool FitsAquarium(FishSO candidate)
        {
            return candidate.LengthRangeCm.y <= maxAquariumLengthCm;
        }

        private void OnValidate()
        {
            if (minCastSpeed <= 0f || maxCastSpeed < minCastSpeed || chargeTime <= 0f || maxLineLength <= 0f)
            {
                Debug.LogError($"{name}: cast values must be positive and ordered.", this);
            }

            if (biteDelay.y < biteDelay.x || hookWindow <= 0f || pullDuration.x <= 0f || restDuration.x <= 0f
                || pullDuration.y < pullDuration.x || restDuration.y < restDuration.x)
            {
                Debug.LogError($"{name}: bite, pull and rest timings must be positive and ordered.", this);
            }

            if (reelRate <= 0f || tensionRise <= 0f || tensionFall <= 0f || startTension >= 1f || startProgress >= 1f)
            {
                Debug.LogError($"{name}: reel values would make a catch impossible or instant.", this);
            }

            if (Array.IndexOf(fish, null) >= 0)
            {
                Debug.LogError($"{name}: the fish list has an empty slot.", this);
            }

            if (bucketCapacity <= 0)
            {
                Debug.LogError($"{name}: the bucket must hold at least one fish.", this);
            }

            foreach (FishSO candidate in fish)
            {
                if (candidate != null && !FitsAquarium(candidate))
                {
                    Debug.LogError($"{name}: {candidate.name} is too long for an aquarium and will never bite.", this);
                }
            }

            foreach (WaterType water in (WaterType[])Enum.GetValues(typeof(WaterType)))
            {
                if (PickFish(water, 0f) == null)
                {
                    Debug.LogError($"{name}: no fish lives in {water} water.", this);
                }
            }
        }
    }
}
