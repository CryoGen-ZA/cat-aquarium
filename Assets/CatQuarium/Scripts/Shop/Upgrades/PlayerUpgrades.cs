using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player;
using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Shop.Upgrades
{
    /// One player's own upgrades. The host keeps them with that player's fish.
    public class PlayerUpgrades : UpgradeHolder
    {
        [SerializeField] private FirstPersonController player;

        public override UpgradeScope Scope => UpgradeScope.Personal;

        protected override void Awake()
        {
            base.Awake();
            Changed += Apply;
        }

        public override void OnStartServer()
        {
            Bind(NetworkManager.GetComponent<FishBucketStore>().LevelsFor(Owner.ClientId));
        }

        public override void OnStartClient()
        {
            Apply();
        }

        /// Asks the host to buy a tier for this player.
        [ServerRpc]
        public void RequestBuy(UpgradeKind kind, int tier)
        {
            Buy(kind, tier);
        }

        /// Sends the levels again after the host has restored saved ones. Host only.
        [Server]
        public void Refresh()
        {
            Publish();
        }

        private void Apply()
        {
            player.SpeedMultiplier = Value(UpgradeKind.MovementSpeed, 1f);
        }
    }
}
