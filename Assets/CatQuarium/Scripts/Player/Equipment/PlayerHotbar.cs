using System;
using CatQuarium.Shop.Building;
using CatQuarium.Player;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Player.Equipment
{
    /// <summary>
    /// A player's equipment slots. The owner chooses a slot; the host decides what the slots hold.
    /// </summary>
    public class PlayerHotbar : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;
        private const int WaterMask = 1 << 4;
        private const float WaterProbe = 100f;
        private const float DropSpread = 0.2f;

        [Serializable]
        private struct HeldVisual
        {
            public EquipmentSO Item;
            public GameObject Visual;
        }

        [SerializeField] private EquipmentCatalogSO catalog;
        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private Transform aim;
        [SerializeField] private SelectionInput selection;
        [SerializeField] private InputActionReference drop;
        [Tooltip("What shows in the paws for each piece of equipment.")]
        [SerializeField] private HeldVisual[] held;

        private readonly SyncList<int> _items = new SyncList<int>();
        private readonly SyncVar<int> _selected = new SyncVar<int>();

        private HotbarSlots _slots;
        private EquipmentRack _rack;
        // The owner's own choice, ahead of the host's copy so switching feels immediate.
        private int _chosen;

        /// Raised after the slots, the selection or the use of the paws changes.
        public event Action Changed;

        public int SlotCount => catalog.SlotCount;
        public int Selected => IsOwner ? _chosen : _selected.Value;
        public bool IsFull => FirstFreeSlot() < 0;

        /// What the paws hold right now: nothing while they are busy with something else.
        public EquipmentSO Equipped => hands.IsFree ? GetItem(Selected) : null;

        private void Awake()
        {
            _items.OnChange += (operation, index, previous, next, asServer) =>
            {
                if (operation == SyncListOperation.Complete)
                {
                    Refresh();
                }
            };
            _selected.OnChange += (previous, next, asServer) => Refresh();
        }

        private void OnEnable()
        {
            hands.Changed += Refresh;
        }

        private void Update()
        {
            if (!IsOwner || !player.AcceptsInput || !hands.IsFree) return;

            if (selection.TryRead(_chosen, SlotCount, out int slot))
            {
                _chosen = slot;
                RequestSelect(slot);
                Refresh();
            }

            if (drop.action.WasPressedThisFrame() && GetItem(_chosen) != null)
            {
                bool aimed = Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                    QueryTriggerInteraction.Ignore) && ClearSpace.IsRestingSurface(hit);
                RequestDrop(_chosen, aimed ? hit.point : transform.position);
            }
        }

        private void OnDisable()
        {
            hands.Changed -= Refresh;
        }

        public override void OnStartServer()
        {
            _rack = FindAnyObjectByType<EquipmentRack>();
            _slots = new HotbarSlots(catalog.SlotCount);
            for (int i = 0; i < _slots.Count; i++)
            {
                _items.Add(HotbarSlots.Empty);
            }
        }

        public override void OnStartClient()
        {
            if (IsOwner)
            {
                selection.Enable();
                drop.action.Enable();
            }

            Refresh();
        }

        // A player who leaves drops their equipment where they stood.
        public override void OnStopServer()
        {
            // Not when everything is shutting down: nothing may be spawned into a closing scene.
            if (!ServerManager.Started || !gameObject.scene.isLoaded) return;

            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots.TryTake(i, out int item, out int home))
                {
                    Spawn(item, home, transform.position + transform.right * (i * DropSpread));
                }
            }
        }

        public EquipmentSO GetItem(int slot)
        {
            if (slot < 0 || slot >= _items.Count || _items[slot] == HotbarSlots.Empty) return null;
            return catalog.Items[_items[slot]];
        }

        /// Asks the host for an item lying in the world.
        [ServerRpc]
        public void RequestPickUp(EquipmentPickup pickup)
        {
            if (pickup == null || !pickup.IsSpawned) return;
            if (!building.IsWithinReach(transform.position, pickup.transform.position)) return;
            if (!_slots.TryAdd(catalog.IndexOf(pickup.Item), pickup.Home)) return;

            Mirror();
            ServerManager.Despawn(pickup.NetworkObject);
        }

        /// Asks the host to bring a rack position's item back to it.
        [ServerRpc]
        public void RequestRecall(int spot)
        {
            if (_rack == null || spot < 0 || spot >= _rack.SpotCount) return;
            if (!building.IsWithinReach(transform.position, _rack.GetSpot(spot))) return;

            _rack.Recall(spot);
        }

        /// Asks the host to put the chosen item back on a rack position.
        public void RequestHang(int spot)
        {
            RequestHang(_chosen, spot);
        }

        /// Changes where an item in this hotbar belongs. Host only.
        [Server]
        public void ReplaceHome(int from, int to)
        {
            _slots.ReplaceHome(from, to);
        }

        [ServerRpc]
        private void RequestHang(int slot, int spot)
        {
            if (_rack == null || spot < 0 || spot >= _rack.SpotCount) return;
            if (!building.IsWithinReach(transform.position, _rack.GetSpot(spot))) return;

            EquipmentSO item = GetItem(slot);
            if (item == null || !_rack.CanHang(spot, item)) return;
            if (!_slots.TryTake(slot, out _, out int home)) return;

            Mirror();
            _rack.Hang(spot, home);
        }

        private int FirstFreeSlot()
        {
            for (int i = HotbarSlots.PawsSlot + 1; i < _items.Count; i++)
            {
                if (_items[i] == HotbarSlots.Empty) return i;
            }

            return -1;
        }

        [ServerRpc]
        private void RequestSelect(int slot)
        {
            if (slot < 0 || slot >= _slots.Count) return;

            _selected.Value = slot;
            Refresh();
        }

        [ServerRpc]
        private void RequestDrop(int slot, Vector3 point)
        {
            if (!_slots.TryTake(slot, out int item, out int home)) return;

            bool usable = building.IsWithinReach(transform.position, point)
                && ClearSpace.TryFindRestingPlace(point, out point) && !IsUnderWater(point);
            Mirror();
            Spawn(item, home, usable ? point : transform.position);
        }

        // Anything dropped into deep water could never be reached again.
        private static bool IsUnderWater(Vector3 point)
        {
            return Physics.Raycast(point + Vector3.up * WaterProbe, Vector3.down, WaterProbe, WaterMask);
        }

        private void Spawn(int item, int home, Vector3 position)
        {
            Quaternion rotation = Quaternion.Euler(0f, transform.eulerAngles.y + 90f, 0f);
            EquipmentPickup.Spawn(catalog.Items[item], home, position, rotation);
        }

        private void Mirror()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_items[i] != _slots.Get(i))
                {
                    _items[i] = _slots.Get(i);
                }
            }

            Refresh();
        }

        private void Refresh()
        {
            EquipmentSO equipped = Equipped;
            foreach (HeldVisual visual in held)
            {
                visual.Visual.SetActive(visual.Item == equipped);
            }

            Changed?.Invoke();
        }
    }
}
