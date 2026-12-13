using CatQuarium.Shop.Building;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Cleaning
{
    /// <summary>
    /// The dirt a player has swept up and not yet thrown out. Held in the paws' dustpan, whatever else they carry; it
    /// is emptied at a <see cref="DustBin"/>. Not saved: a player who leaves or reloads starts with an empty one.
    /// </summary>
    public class PlayerDustpan : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;

        [SerializeField] private BuildCatalogSO building;

        private readonly SyncVar<int> _load = new SyncVar<int>();

        private ShopDirt _dirt;

        /// How much dirt is in it, on any machine.
        public int Load => _load.Value;

        public override void OnStartNetwork()
        {
            _dirt = FindAnyObjectByType<ShopDirt>();
        }

        /// Whether an amount of dirt fits in what is left of a dustpan.
        public static bool CanTake(int load, int amount, int capacity)
        {
            return amount > 0 && load + amount <= capacity;
        }

        /// Whether the patch with this id would fit, on any machine.
        public bool HasRoomFor(int spot)
        {
            return _dirt.TryFind(spot, out DirtSpotData data) && CanTake(Load, data.Amount, _dirt.Config.DustpanCapacity);
        }

        /// Adds dirt unless it does not fit. Host only.
        [Server]
        public bool TryAdd(int amount)
        {
            if (!CanTake(Load, amount, _dirt.Config.DustpanCapacity)) return false;

            _load.Value += amount;
            return true;
        }

        /// Asks the host to empty the dustpan into a dustbin within reach.
        [ServerRpc]
        public void RequestEmpty()
        {
            if (Load == 0) return;

            foreach (Collider found in Physics.OverlapSphere(transform.position, building.Reach, AimMask,
                         QueryTriggerInteraction.Collide))
            {
                DustBin bin = found.GetComponentInParent<DustBin>();
                if (bin == null || !building.IsWithinReach(transform.position, bin.transform.position)) continue;

                _load.Value = 0;
                return;
            }
        }
    }
}
