using System;
using FishNet.Object;
using Unity.Scripting.LifecycleManagement;

namespace CatQuarium.Shop.Upgrades
{
    /// The upgrades the shop owns, shared by everyone. A scene object beside the business's money.
    public partial class BusinessUpgrades : UpgradeHolder
    {
        /// The scene's one, or null.
        [AutoStaticsCleanup]
        public static BusinessUpgrades Instance { get; private set; }

        public override UpgradeScope Scope => UpgradeScope.Business;

        /// <summary>
        /// Raised with the shop's upgrades when its levels change, and with null as it leaves the game. For things that
        /// outlast a session.
        /// </summary>
        [AutoStaticsCleanup]
        public static event Action<BusinessUpgrades> AnyChanged;

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            Changed += NotifyAll;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void OnStartServer()
        {
            Bind(new int[UpgradeCatalogSO.KindCount]);
        }

        // The next session starts with the shop as built.
        public override void OnStopNetwork()
        {
            AnyChanged?.Invoke(null);
        }

        /// Asks the host to buy a tier. Any player may.
        [ServerRpc(RequireOwnership = false)]
        public void RequestBuy(UpgradeKind kind, int tier)
        {
            Buy(kind, tier);
        }

        private void NotifyAll()
        {
            AnyChanged?.Invoke(this);
        }
    }
}
