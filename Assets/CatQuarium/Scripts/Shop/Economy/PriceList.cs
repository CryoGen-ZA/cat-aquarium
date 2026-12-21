using System;
using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Economy
{
    /// The shop's prices, shared by everyone. The host owns them.
    public class PriceList : NetworkBehaviour
    {
        private const int MaxKeyLength = 64;

        [SerializeField] private EconomySO config;

        private readonly SyncDictionary<string, int> _prices = new SyncDictionary<string, int>();

        /// Raised after a price changes.
        public event Action Changed;

        /// The prices the players have set, by <see cref="ISellable.PriceKey"/>.
        public IEnumerable<KeyValuePair<string, int>> Chosen => _prices;

        private void Awake()
        {
            _prices.OnChange += OnPricesChanged;
        }

        public override void OnStartServer()
        {
            _prices.Clear();
        }

        /// What one of these sells for, in cents. Meaningful once spawned.
        public int Get(ISellable item)
        {
            return _prices.TryGetValue(item.PriceKey, out int price) ? price : item.DefaultPrice;
        }

        /// Asks the host to raise a price, or lower it with a negative step.
        [ServerRpc(RequireOwnership = false)]
        public void RequestStep(string key, int defaultPrice, int step)
        {
            if (!IsValid(key)) return;

            // A step, not a new price, so quick presses and two players at once all count.
            int price = _prices.TryGetValue(key, out int current) ? current : defaultPrice;
            _prices[key] = Stepped(price, step / Money.Smallest * Money.Smallest, config.MaxPrice);
        }

        /// Asks the host to drop the price the players set, so the item sells at its default again.
        [ServerRpc(RequireOwnership = false)]
        public void RequestReset(string key)
        {
            if (!IsValid(key)) return;

            _prices.Remove(key);
        }

        /// Sets a saved price. Host only.
        [Server]
        public void Restore(string key, int price)
        {
            _prices[key] = Stepped(price, 0, config.MaxPrice);
        }

        /// A price after a step, kept between nothing and the most allowed.
        public static int Stepped(int price, int step, int max)
        {
            return (int)Math.Clamp((long)price + step, 0L, max);
        }

        private static bool IsValid(string key)
        {
            return !string.IsNullOrEmpty(key) && key.Length <= MaxKeyLength;
        }

        private void OnPricesChanged(SyncDictionaryOperation operation, string key, int value, bool asServer)
        {
            if (operation == SyncDictionaryOperation.Complete)
            {
                Changed?.Invoke();
            }
        }
    }
}
