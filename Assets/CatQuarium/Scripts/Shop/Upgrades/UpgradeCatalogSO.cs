using System;
using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Upgrades
{
    /// One purchase on a track.
    [Serializable]
    public class UpgradeTier
    {
        [SerializeField] private string name;
        [SerializeField] private string description;
        [Tooltip("Fins it costs.")]
        [SerializeField] private int price;
        [Tooltip("Speed multiplier for rod, movement and bike; fish held for the bucket. Unused for rooms.")]
        [SerializeField] private float value;
        [Tooltip("What owning it adds to the shop's bills. Business upgrades only.")]
        [SerializeField] private RunningCosts runningCosts;

        public string Name => name;
        public string Description => description;
        /// Cents it costs.
        public int Price => Money.FromFins(price);
        public float Value => value;
        public RunningCosts RunningCosts => runningCosts;

        public UpgradeTier(string name, string description, int price, float value = 0f,
            RunningCosts runningCosts = default)
        {
            this.name = name;
            this.description = description;
            this.price = price;
            this.value = value;
            this.runningCosts = runningCosts;
        }
    }

    /// Upgrades of one kind, bought in order.
    [Serializable]
    public class UpgradeTrack
    {
        [SerializeField] private UpgradeKind kind;
        [SerializeField] private UpgradeScope scope;
        [SerializeField] private string title;
        [SerializeField] private UpgradeTier[] tiers;

        public UpgradeKind Kind => kind;
        public UpgradeScope Scope => scope;
        public string Title => title;
        public IReadOnlyList<UpgradeTier> Tiers => tiers;

        public UpgradeTrack(UpgradeKind kind, UpgradeScope scope, string title, params UpgradeTier[] tiers)
        {
            this.kind = kind;
            this.scope = scope;
            this.title = title;
            this.tiers = tiers;
        }
    }

    /// Every upgrade that can be bought. A level is how many tiers of a track are owned.
    [CreateAssetMenu(menuName = "Cat-Quarium/Upgrades", fileName = "Upgrades")]
    public class UpgradeCatalogSO : ScriptableObject
    {
        [SerializeField] private UpgradeTrack[] tracks =
        {
            new UpgradeTrack(UpgradeKind.StoreExpansion, UpgradeScope.Business, "Store",
                new UpgradeTier("Store Expansion I", "Opens a wing on the east side of the shop.", 1500,
                    runningCosts: new RunningCosts(30, 0.8f, 0f)),
                new UpgradeTier("Store Expansion II", "Opens a wing on the west side of the shop.", 3000,
                    runningCosts: new RunningCosts(50, 1.25f, 0f)),
                new UpgradeTier("Store Expansion III", "Opens a second wing on the west side.", 6000,
                    runningCosts: new RunningCosts(80, 1.65f, 0f))),
            new UpgradeTrack(UpgradeKind.BreedingRoom, UpgradeScope.Business, "Breeding",
                new UpgradeTier("Breeding Room I", "A separate room for breeding fish, off the backroom.", 2000,
                    runningCosts: new RunningCosts(40, 1.25f, 1.25f)),
                new UpgradeTier("Breeding Room II", "A larger breeding room with more breeding tanks.", 4000,
                    runningCosts: new RunningCosts(60, 2f, 2f))),
            new UpgradeTrack(UpgradeKind.FishingRod, UpgradeScope.Personal, "Fishing rod",
                new UpgradeTier("Enhanced Fishing Rod I", "Quicker bites and reeling. Rare fish bite.", 300, 1.15f),
                new UpgradeTier("Enhanced Fishing Rod II", "Quicker bites and reeling. Epic fish bite.", 800, 1.3f),
                new UpgradeTier("Enhanced Fishing Rod III", "Quicker bites and reeling. Legendary fish bite.",
                    2000, 1.5f)),
            new UpgradeTrack(UpgradeKind.MovementSpeed, UpgradeScope.Personal, "Movement",
                new UpgradeTier("Enhanced Movement Speed", "Walk and run faster.", 400, 1.2f)),
            new UpgradeTrack(UpgradeKind.BikeSpeed, UpgradeScope.Personal, "Bicycle",
                new UpgradeTier("Enhanced Bike Speed I", "A faster bicycle while you drive.", 300, 1.2f),
                new UpgradeTier("Enhanced Bike Speed II", "A faster bicycle still.", 700, 1.4f)),
            new UpgradeTrack(UpgradeKind.Bucket, UpgradeScope.Personal, "Bucket",
                new UpgradeTier("Enhanced Bucket I", "Your bucket holds 8 fish.", 150, 8f),
                new UpgradeTier("Enhanced Bucket II", "Your bucket holds 10 fish.", 400, 10f),
                new UpgradeTier("Enhanced Bucket III", "Your bucket holds 15 fish.", 900, 15f)),
            new UpgradeTrack(UpgradeKind.StockRange, UpgradeScope.Business, "Stock range",
                new UpgradeTier("Stock Range I", "Order rocks and plants.", 500),
                new UpgradeTier("Stock Range II", "Order water conditioner and driftwood.", 1200),
                new UpgradeTier("Stock Range III", "Order filters.", 2500))
        };

        public IReadOnlyList<UpgradeTrack> Tracks => tracks;

        /// How many kinds of upgrade there are, for arrays of levels.
        public static int KindCount { get; } = Enum.GetValues(typeof(UpgradeKind)).Length;

        /// The track of a kind, or null.
        public UpgradeTrack Find(UpgradeKind kind)
        {
            foreach (UpgradeTrack track in tracks)
            {
                if (track.Kind == kind) return track;
            }

            return null;
        }

        /// The value of the tier at a level, or <paramref name="without"/> at level zero.
        public float Value(UpgradeKind kind, int level, float without)
        {
            UpgradeTrack track = Find(kind);
            if (track == null || level <= 0) return without;

            return track.Tiers[Mathf.Min(level, track.Tiers.Count) - 1].Value;
        }

        /// <summary>
        /// Why a tier cannot be bought, or null if it can.
        /// </summary>
        /// <param name="level">Tiers of the track already owned.</param>
        /// <param name="tier">The tier wanted, counting from 1.</param>
        /// <param name="price">Its cost in cents.</param>
        /// <param name="balance">Cents held.</param>
        public static string Refusal(int level, int tier, int price, int balance)
        {
            if (tier <= level) return "Owned";
            if (tier > level + 1) return "Locked";
            return BusinessAccount.CanAfford(balance, price) ? null : "Not enough Fins";
        }

        private void OnValidate()
        {
            bool[] seen = new bool[KindCount];
            foreach (UpgradeTrack track in tracks)
            {
                if (seen[(int)track.Kind])
                {
                    Debug.LogError($"{name}: {track.Kind} has two tracks.", this);
                }

                seen[(int)track.Kind] = true;
                foreach (UpgradeTier tier in track.Tiers)
                {
                    bool needsValue = track.Scope == UpgradeScope.Personal;
                    if (string.IsNullOrWhiteSpace(tier.Name) || tier.Price < 0 || needsValue && tier.Value <= 0f)
                    {
                        Debug.LogError($"{name}: a {track.Kind} tier needs a name, a price and a positive value.", this);
                    }

                    // Only the shop's upgrades are billed.
                    if (tier.RunningCosts.IsNegative || needsValue && !tier.RunningCosts.IsFree)
                    {
                        Debug.LogError($"{name}: {tier.Name} has running costs that are negative or never billed.", this);
                    }
                }
            }

            if (Array.IndexOf(seen, false) >= 0)
            {
                Debug.LogError($"{name}: every kind of upgrade needs a track.", this);
            }
        }
    }
}
