using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// A shelf with a fixed set of slots, each holding one item.
    public class TankShelf : NetworkBehaviour, IPickUpRule
    {
        [SerializeField] private ShelfSlot[] slots;

        private readonly SyncList<NetworkObject> _items = new SyncList<NetworkObject>();

        public int SlotCount => slots.Length;

        public bool CanPickUp
        {
            get
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!IsFree(i)) return false;
                }

                return true;
            }
        }

        public override void OnStartServer()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                _items.Add(null);
            }
        }

        public bool IsFree(int slot)
        {
            return slot >= _items.Count || _items[slot] == null;
        }

        /// What stands in a slot, or null.
        public NetworkObject GetItem(int slot)
        {
            return IsFree(slot) ? null : _items[slot];
        }

        public Transform GetSlot(int slot)
        {
            return slots[slot].transform;
        }

        /// Puts a spawned item in a slot. Host only.
        [Server]
        public void Occupy(int slot, ShelfItem item)
        {
            item.Shelf = this;
            _items[slot] = item.GetComponent<NetworkObject>();
        }

        /// Empties whichever slot holds an item. Host only.
        [Server]
        public void Release(ShelfItem item)
        {
            NetworkObject target = item.GetComponent<NetworkObject>();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] == target)
                {
                    _items[i] = null;
                }
            }
        }
    }
}
