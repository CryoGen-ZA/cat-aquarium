using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Economy
{
    /// The money the shop has, shared by everyone. The host owns it. Below nothing, the shop is in debt.
    public class BusinessAccount : NetworkBehaviour
    {
        [SerializeField] private EconomySO config;

        private readonly SyncVar<int> _balance = new SyncVar<int>();

        public EconomySO Config => config;

        /// Cents held. Meaningful once spawned.
        public int Balance => _balance.Value;

        public override void OnStartServer()
        {
            _balance.Value = config.StartingBalance;
        }

        /// Adds cents, or takes them with a negative amount. Host only.
        [Server]
        public void Add(int amount)
        {
            _balance.Value = After(_balance.Value, amount);
        }

        /// Takes cents for a purchase, or nothing if there is not enough. Host only.
        [Server]
        public bool TrySpend(int cost)
        {
            if (!CanAfford(_balance.Value, cost)) return false;

            _balance.Value -= cost;
            return true;
        }

        /// Whether a balance covers a cost.
        public static bool CanAfford(int balance, int cost)
        {
            return cost >= 0 && balance >= cost;
        }

        /// Sets the balance to a saved one. Host only.
        [Server]
        public void Restore(int balance)
        {
            _balance.Value = After(0, balance);
        }

        /// A balance after a change, which may leave a debt. Never wraps round at either end.
        public static int After(int balance, int change)
        {
            return (int)Math.Clamp((long)balance + change, -int.MaxValue, int.MaxValue);
        }
    }
}
