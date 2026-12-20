using System;
using System.Collections.Generic;
using CatQuarium.Environment.World;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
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
        [Tooltip("A cast must land at least this many metres from the player, or it fails.")]
        [SerializeField] private float minCastDistance = 12f;

        [Header("Bite")]
        [SerializeField] private Vector2 biteDelay = new Vector2(2f, 7f);
        [SerializeField] private float hookWindow = 1f;

        [Header("Hotspots")]
        [SerializeField] private float hotspotRadius = 2.2f;
        [SerializeField] private float hotspotSeconds = 90f;
        [SerializeField] private int hotspotCatches = 3;
        [SerializeField] private float hotspotSearchSeconds = 2f;
        [SerializeField, Range(0f, 1f)] private float goldenChance = 0.15f;
        [SerializeField, Range(0.1f, 1f)] private float hotspotWait = 0.45f;
        [SerializeField, Range(0f, 1f)] private float centreQuality = 0.25f;
        [SerializeField, Range(0f, 1f)] private float goldenMutationBonus = 0.2f;

        [Header("Reel")]
        [SerializeField] private float startTension = 0.3f;
        [Tooltip("The fish is landed once the bobber is this many metres from the player.")]
        [SerializeField] private float catchDistance = 3f;
        [Tooltip("The farthest, in metres, a fish can drag the bobber past where it was hooked.")]
        [SerializeField] private float dragLimit = 3f;
        [Tooltip("Metres per second the bobber comes in while the fish is tired and the reel is held.")]
        [SerializeField] private float reelSpeed = 3f;
        [Tooltip("Metres per second the bobber comes in when reeling a fish that still has fight in it.")]
        [SerializeField] private float activeReelSpeed = 0.3f;
        [Tooltip("Metres per second the fish drags the bobber out while it pulls and the player does not lean against it.")]
        [SerializeField] private float dragSpeed = 1.5f;
        [Tooltip("Tension per second when the fish pulls with the bobber at its drag limit and the player does not lean "
                 + "against it. Applies only after the minimum fight time.")]
        [SerializeField] private float tautStrain = 0.3f;
        [Tooltip("Tension per second the pull adds when the player does not lean against it.")]
        [SerializeField] private float tensionRise = 0.35f;
        [Tooltip("Tension per second from reeling against a fish that is not tired.")]
        [SerializeField] private float reelStrain = 0.5f;
        [SerializeField] private float pullTensionMultiplier = 1.2f;
        [SerializeField] private float tensionFall = 0.6f;
        [Tooltip("Seconds between the fish picking a new side (left or right) to pull towards.")]
        [SerializeField] private Vector2 pullChangeInterval = new Vector2(0.3f, 1f);

        [Header("Fight")]
        [Tooltip("The fish cannot tire sooner than this many seconds after being hooked.")]
        [SerializeField] private float minFightTime = 8f;
        [Tooltip("Every fish is tired by this many seconds after being hooked, whatever the player does.")]
        [SerializeField] private float maxFightTime = 12f;
        [Tooltip("Extra stamina lost per second of a perfect counter-lean, before dividing by the fish's strength.")]
        [SerializeField] private float staminaDrain = 0.1f;
        [Tooltip("Stamina a tired fish regains per second.")]
        [SerializeField] private float staminaRecover = 0.05f;
        [Tooltip("The fish is tired once its stamina falls to this.")]
        [SerializeField, Range(0f, 1f)] private float tiredThreshold = 0.2f;
        [Tooltip("A tired fish fights again once its stamina climbs back to this.")]
        [SerializeField, Range(0f, 1f)] private float recoveredThreshold = 0.6f;
        [Tooltip("The farthest, in metres, a fighting fish can drag the bobber from where it was hooked.")]
        [SerializeField] private float swimRadius = 3f;
        [Tooltip("Metres per second the bobber swims.")]
        [SerializeField] private float swimSpeed = 4f;
        [Tooltip("Share of the swim speed a fish has left once it has no stamina.")]
        [SerializeField, Range(0f, 1f)] private float tiredSwimFactor = 0.25f;
        [Tooltip("Share of the swim speed kept while the fish rests between pulls or is tired.")]
        [SerializeField, Range(0f, 1f)] private float restSwimFactor = 0.2f;
        [Tooltip("How far, in metres, the rod base moves toward the player's input.")]
        [SerializeField] private float handReach = 0.12f;
        [Tooltip("How far, in degrees, the rod turns toward the player's input.")]
        [SerializeField] private float handTurnDegrees = 12f;
        [Tooltip("Seconds the rod base takes to follow the player's input.")]
        [SerializeField] private float handSmoothTime = 0.1f;
        [Tooltip("The most the rod bends, in degrees along its whole length, to point its tip at the bobber.")]
        [SerializeField] private float maxBendDegrees = 90f;

        [Header("Fish")]
        [Tooltip("Chance that a caught fish has a rare colour.")]
        [SerializeField, Range(0f, 1f)] private float mutationChance = 0.05f;
        [SerializeField] private int bucketCapacity = 5;
        [SerializeField] private FishSO[] fish = Array.Empty<FishSO>();
        [Header("In tanks")]
        [SerializeField] private FishSwimming swimming = new FishSwimming();

        internal float HotspotRadius => hotspotRadius;
        internal float HotspotSeconds => hotspotSeconds;
        internal int HotspotCatches => hotspotCatches;
        internal float HotspotSearchSeconds => hotspotSearchSeconds;
        internal float GoldenChance => goldenChance;
        internal float HotspotWait => hotspotWait;
        internal float CentreQuality => centreQuality;
        internal float GoldenMutationBonus => goldenMutationBonus;

        public float MinCastSpeed => minCastSpeed;
        public float MaxCastSpeed => maxCastSpeed;
        public float ChargeTime => chargeTime;
        public float CastLift => castLift;
        public float CastGravity => castGravity;
        public float MaxLineLength => maxLineLength;
        public Vector2 BiteDelay => biteDelay;
        public float HookWindow => hookWindow;
        public float StartTension => startTension;
        public float MinCastDistance => minCastDistance;
        public float CatchDistance => catchDistance;
        public float DragLimit => dragLimit;
        public float ReelSpeed => reelSpeed;
        public float ActiveReelSpeed => activeReelSpeed;
        public float DragSpeed => dragSpeed;
        public float TautStrain => tautStrain;
        public float TensionRise => tensionRise;
        public float ReelStrain => reelStrain;
        public float PullTensionMultiplier => pullTensionMultiplier;
        public float TensionFall => tensionFall;
        public Vector2 PullChangeInterval => pullChangeInterval;
        public float MinFightTime => minFightTime;
        public float MaxFightTime => maxFightTime;
        /// Stamina lost per second whatever the player does: just enough to tire any fish by the maximum fight time.
        public float BaseStaminaDrain => (1f - tiredThreshold) / maxFightTime;
        public float StaminaDrain => staminaDrain;
        public float StaminaRecover => staminaRecover;
        public float TiredThreshold => tiredThreshold;
        public float RecoveredThreshold => recoveredThreshold;
        public float MaxBendDegrees => maxBendDegrees;
        public float HandReach => handReach;
        public float HandTurnDegrees => handTurnDegrees;
        public float HandSmoothTime => handSmoothTime;
        public float SwimRadius => swimRadius;
        public float SwimSpeed => swimSpeed;
        public float TiredSwimFactor => tiredSwimFactor;
        public float RestSwimFactor => restSwimFactor;

        public float MutationChance => mutationChance;
        /// Fish a bucket holds before any upgrade.
        public int BucketCapacity => bucketCapacity;
        public IReadOnlyList<FishSO> Fish => fish;
        public FishSwimming Swimming => swimming;

        /// Position of a species in <see cref="Fish"/>, or -1.
        public int IndexOf(FishSO species)
        {
            return Array.IndexOf(fish, species);
        }

        /// <summary>
        /// Picks a fish living in the given water, weighted by rarity.
        /// </summary>
        /// <param name="water">The water the line is in.</param>
        /// <param name="roll">Random value from 0 to 1.</param>
        /// <param name="best">The rarest kind the angler's rod can take.</param>
        /// <param name="rodLevel">The angler's rod upgrade level.</param>
        /// <returns>The fish, or null if nothing the rod can take lives in that water.</returns>
        public FishSO PickFish(WaterType water, float roll, FishRarity best = FishRarity.Common, int rodLevel = 0)
        {
            float total = 0f;
            foreach (FishSO candidate in fish)
            {
                if (CanBite(candidate, water, best, rodLevel))
                {
                    total += candidate.RarityWeight;
                }
            }

            float remaining = roll * total;
            FishSO picked = null;
            foreach (FishSO candidate in fish)
            {
                if (!CanBite(candidate, water, best, rodLevel)) continue;

                picked = candidate;
                remaining -= candidate.RarityWeight;
                if (remaining < 0f) break;
            }

            return picked;
        }

        private static bool CanBite(FishSO candidate, WaterType water, FishRarity best, int rodLevel)
        {
            if (candidate == null || candidate.Water != water) return false;

            // A fish with a rod limit goes by the rod level alone; any other goes by the rod's rarity.
            return candidate.HasRodLimit ? rodLevel <= candidate.MaxRodLevel : candidate.Rarity <= best;
        }

        private void OnValidate()
        {
            if (hotspotRadius <= 0f || hotspotSeconds <= 0f || hotspotSearchSeconds <= 0f || hotspotCatches < 1
                || minCastDistance + 2f * hotspotRadius >= maxLineLength || hotspotWait <= 0f)
            {
                Debug.LogError($"{name}: check hotspot size, catches, duration, search and bite times.", this);
            }

            if (minCastSpeed <= 0f || maxCastSpeed < minCastSpeed || chargeTime <= 0f || maxLineLength <= 0f)
            {
                Debug.LogError($"{name}: cast values must be positive and ordered.", this);
            }

            if (biteDelay.y < biteDelay.x || hookWindow <= 0f || pullChangeInterval.x <= 0f
                || pullChangeInterval.y < pullChangeInterval.x)
            {
                Debug.LogError($"{name}: bite and pull timings must be positive and ordered.", this);
            }

            if (reelSpeed <= 0f || activeReelSpeed < 0f || dragSpeed < 0f || tautStrain < 0f || dragLimit <= 0f || tensionRise <= 0f
                || tensionFall <= 0f || startTension >= 1f)
            {
                Debug.LogError($"{name}: reel values would make a catch impossible or instant.", this);
            }

            if (catchDistance <= 0f || minCastDistance <= catchDistance || minCastDistance >= maxLineLength)
            {
                Debug.LogError($"{name}: the catch distance must be positive, below the minimum cast, which must be "
                               + "shorter than the line.", this);
            }

            if (handReach < 0f || handTurnDegrees < 0f || handSmoothTime <= 0f)
            {
                Debug.LogError($"{name}: the rod hand reach and turn cannot be negative, and it needs a follow time.",
                    this);
            }

            if (maxBendDegrees < 0f || maxBendDegrees >= 180f)
            {
                Debug.LogError($"{name}: the rod bend must be between zero and a half turn.", this);
            }

            if (reelStrain <= 0f || swimRadius < 0f || swimSpeed <= 0f)
            {
                Debug.LogError($"{name}: reeling must strain the line, and swimming needs speed.", this);
            }

            if (minFightTime < 0f || maxFightTime <= minFightTime || staminaDrain <= 0f || staminaRecover <= 0f
                || recoveredThreshold <= tiredThreshold)
            {
                Debug.LogError($"{name}: stamina must always drain and recover, the fight time cannot be negative, "
                               + "the longest fight must exceed the shortest, and recovery must exceed the tired level.", this);
            }

            if (Array.IndexOf(fish, null) >= 0)
            {
                Debug.LogError($"{name}: the fish list has an empty slot.", this);
            }

            if (bucketCapacity <= 0)
            {
                Debug.LogError($"{name}: the bucket must hold at least one fish.", this);
            }

            foreach (WaterType water in (WaterType[])Enum.GetValues(typeof(WaterType)))
            {
                if (PickFish(water, 0f) == null)
                {
                    Debug.LogError($"{name}: no common fish lives in {water} water.", this);
                }
            }
        }
    }
}
