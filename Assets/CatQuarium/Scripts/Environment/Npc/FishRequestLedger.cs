using CatQuarium.Aquatics.Fishing;
using CatQuarium.Environment.Day;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Upgrades;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// The fish the collector is asking for and by when. The collector visits the shop now and then; the host offers a
    /// request when they show up. Once a player accepts it, the deadline is kept in days and the collector comes back on
    /// that day; an offer nobody accepts is dropped. Nothing here moves: see
    /// <see cref="CollectorVisitor"/>.
    /// </summary>
    public class FishRequestLedger : NetworkBehaviour
    {
        [SerializeField] private FishRequestSO config;
        [SerializeField] private FishingSO fishing;

        private readonly SyncVar<int> _species = new SyncVar<int>(-1);
        private readonly SyncVar<int> _dueDay = new SyncVar<int>();
        private readonly SyncVar<bool> _accepted = new SyncVar<bool>();

        private DayCycle _clock;
        private int _nextOffer;

        public FishRequestSO Config => config;
        public bool HasRequest => _species.Value >= 0;
        /// The fish asked for, or null.
        public FishSO Species => HasRequest ? fishing.Fish[_species.Value] : null;
        public int DueDay => _dueDay.Value;
        /// Whether a player has taken the request on.
        public bool Accepted => HasRequest && _accepted.Value;
        /// The day on any machine.
        public int Today => Clock != null ? Clock.Day : 0;
        public bool CanBeFilled => HasRequest && FishRequestRules.IsOpen(Today, DueDay);
        /// Whether a new request may be asked now (none open, and the gap since the last has passed).
        public bool OfferDue => !HasRequest && Today >= 1 && Today >= _nextOffer;

        private DayCycle Clock => _clock != null ? _clock : _clock = FindAnyObjectByType<DayCycle>();

        /// What a fish pays, in cents.
        public int RewardFor(FishCatch fishCatch)
        {
            return FishRequestRules.Reward(fishCatch.SaleValue(fishCatch.Species.DefaultPrice), config.RewardMultiplier);
        }

        public override void OnStartServer()
        {
            if (Clock != null)
            {
                Clock.Ending += OnDayEnding;
            }
        }

        public override void OnStopServer()
        {
            if (_clock != null)
            {
                _clock.Ending -= OnDayEnding;
            }
        }

        /// Puts back a saved request, or none. Host only.
        [Server]
        public void Restore(string speciesName, int dueDay, int nextOffer)
        {
            _nextOffer = nextOffer;
            _species.Value = -1;
            _accepted.Value = false;
            for (int i = 0; i < fishing.Fish.Count; i++)
            {
                if (fishing.Fish[i].name == speciesName)
                {
                    _species.Value = i;
                    _dueDay.Value = dueDay;
                    // Only accepted requests are saved.
                    _accepted.Value = true;
                }
            }
        }

        /// What to save: the accepted request's fish by name, or empty, the due day and the first day of the next request.
        public (string species, int dueDay, int nextOffer) Snapshot()
        {
            return (Accepted ? Species.name : string.Empty, DueDay, _nextOffer);
        }

        /// Asks for a fish if nothing is being asked for and it is time. Host only.
        [Server]
        public void OfferIfDue()
        {
            if (OfferDue)
            {
                Offer(Today);
            }
        }

        /// Takes on the request being offered; the days to fill it count from now. Host only.
        [Server]
        public bool Accept()
        {
            if (!HasRequest || _accepted.Value) return false;

            _dueDay.Value = FishRequestRules.DueDay(Today, config.DeadlineDays);
            _accepted.Value = true;
            return true;
        }

        /// Forgets an offer nobody took on; another is made after the usual gap. Host only.
        [Server]
        public void DropIfNotAccepted()
        {
            if (HasRequest && !_accepted.Value)
            {
                End(Today);
            }
        }

        /// Takes the fish at a position in a player's bucket and pays for it, if it is the one asked for. Host only.
        [Server]
        public bool TryFill(PlayerFishBucket bucket, int bucketIndex, FishRecord expected)
        {
            if (!CanBeFilled || expected.Species != _species.Value) return false;

            BusinessAccount account = FindAnyObjectByType<BusinessAccount>();
            if (account == null || !bucket.TryRemove(bucketIndex, expected, out FishCatch fishCatch)) return false;

            account.Add(RewardFor(fishCatch));
            End(Today);
            return true;
        }

        // Runs just before the day number goes up: a request not filled by its due day lapses.
        private void OnDayEnding()
        {
            int today = Clock.Day;
            if (HasRequest && !FishRequestRules.IsOpen(today + 1, DueDay))
            {
                End(today);
            }
        }

        private void End(int day)
        {
            _species.Value = -1;
            _accepted.Value = false;
            _nextOffer = FishRequestRules.NextOffer(day, config.CooldownDays);
        }

        [Server]
        private void Offer(int day)
        {
            int weakest = int.MaxValue;
            foreach (PlayerUpgrades upgrades in FindObjectsByType<PlayerUpgrades>())
            {
                weakest = Mathf.Min(weakest, upgrades.Level(UpgradeKind.FishingRod));
            }

            if (weakest == int.MaxValue) weakest = 0;
            FishSO species = FishRequestRules.Pick(fishing.Fish, weakest, Random.value);
            if (species == null) return;

            _dueDay.Value = FishRequestRules.DueDay(day, config.DeadlineDays);
            _species.Value = fishing.IndexOf(species);
        }

        private void OnValidate()
        {
            if (config == null || fishing == null)
            {
                Debug.LogError($"{name}: needs its request config and the fishing config.", this);
            }
        }
    }
}
