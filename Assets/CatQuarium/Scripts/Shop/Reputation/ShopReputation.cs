using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Aquatics.Tanks;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Reputation
{
    /// <summary>
    /// What the town thinks of the shop, and how well it is decorated. The host owns the reputation; each machine works
    /// out the decoration from what it can see standing in the shop.
    /// </summary>
    public class ShopReputation : NetworkBehaviour
    {
        // Decorations change rarely, and counting them every time would be wasteful.
        private const float RecountSeconds = 1f;

        [SerializeField] private ReputationSO config;

        private readonly SyncVar<float> _value = new SyncVar<float>();
        private readonly Dictionary<PlaceableSO, int> _counts = new Dictionary<PlaceableSO, int>();
        private readonly List<float> _tanks = new List<float>();

        private float _fromDecorations;
        private float _fromDisplayTanks;
        private float _countedAt = float.NegativeInfinity;

        public ReputationSO Config => config;

        /// From 0 to 100. Meaningful once spawned.
        public float Value => _value.Value;

        /// The reputation as shown, from 0 to 5.
        public float Stars => Value / 20f;

        /// The percentage added by plants, posters and the like.
        public float FromDecorations
        {
            get
            {
                Recount();
                return _fromDecorations;
            }
        }

        /// The percentage added by display tanks.
        public float FromDisplayTanks
        {
            get
            {
                Recount();
                return _fromDisplayTanks;
            }
        }

        /// The whole decoration bonus, as a percentage.
        public float Decoration => FromDecorations + FromDisplayTanks;

        /// How often customers come, compared with usual.
        public float Visitors => ReputationRules.At(config.Visitors, Value);

        /// How many things customers want, compared with usual.
        public float Wants => ReputationRules.At(config.Wants, Value) * (1f + Decoration / 100f);

        /// How high a price customers accept, compared with usual.
        public float Prices => ReputationRules.At(config.Prices, Value) * (1f + Decoration / 100f);

        public override void OnStartServer()
        {
            _value.Value = config.Start;
        }

        /// Takes in what one customer thought of their visit, marked down for the state of the store. Host only.
        [Server]
        public void Record(float rating)
        {
            ShopDirt dirt = FindAnyObjectByType<ShopDirt>();
            DirtLevel floor = dirt != null ? dirt.Level : DirtLevel.Clean;
            rating *= ReputationRules.Upkeep(config, floor, DirtyTankShare());
            _value.Value = ReputationRules.After(_value.Value, rating, config.Pull);
        }

        /// Sets the reputation, as when loading a save. Host only.
        [Server]
        public void Restore(float value)
        {
            _value.Value = Mathf.Clamp(value, 0f, 100f);
        }

        /// Counts the decorations again now, rather than waiting.
        public void RecountNow()
        {
            _countedAt = float.NegativeInfinity;
            Recount();
        }

        private static float DirtyTankShare()
        {
            int stocked = 0;
            int dirty = 0;
            foreach (FishTank tank in FindObjectsByType<FishTank>())
            {
                if (!tank.IsSpawned || !tank.Tank.ForSale || tank.Contents.Count == 0) continue;

                stocked++;
                if (tank.IsDirty)
                {
                    dirty++;
                }
            }

            return stocked > 0 ? (float)dirty / stocked : 0f;
        }

        private void Recount()
        {
            if (Time.unscaledTime - _countedAt < RecountSeconds) return;

            _countedAt = Time.unscaledTime;
            _counts.Clear();
            _tanks.Clear();
            foreach (PlacedItem placed in PlacedItem.All)
            {
                if (!placed.IsInGame) continue;

                if (placed.TryGetComponent(out Aquascape aquascape))
                {
                    _tanks.Add(Worth(aquascape));
                }
                else if (placed.Item.DecorationPercent > 0f)
                {
                    _counts.TryGetValue(placed.Item, out int count);
                    _counts[placed.Item] = count + 1;
                }
            }

            float total = 0f;
            foreach (KeyValuePair<PlaceableSO, int> item in _counts)
            {
                total += ReputationRules.Repeated(item.Key.DecorationPercent, item.Value, config.RepeatWorth);
            }

            _fromDecorations = Mathf.Min(total, config.MostFromDecorations);
            _fromDisplayTanks = ReputationRules.DisplayTanks(_tanks, config.FurtherTankWorth);
        }

        private float Worth(Aquascape aquascape)
        {
            int plants = 0;
            int hardscape = 0;
            for (int i = 0; i < aquascape.PieceCount; i++)
            {
                if (aquascape.Catalog.Pieces[aquascape.GetPiece(i).Item].kind == AquaPieceKind.Plant)
                {
                    plants++;
                }
                else
                {
                    hardscape++;
                }
            }

            FishTank tank = aquascape.GetComponent<FishTank>();
            // The records, unlike the fish themselves, are there on every machine.
            return ReputationRules.DisplayTank(config, plants, hardscape, !aquascape.Cover.IsBare, tank.FishCount,
                tank.IsDirty);
        }
    }
}
