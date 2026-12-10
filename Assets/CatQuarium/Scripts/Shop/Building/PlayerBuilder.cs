using CatQuarium.Shop.Cleaning;
using CatQuarium.Shop.Economy;
using CatQuarium.Player;
using FishNet.Connection;
using FishNet.Object;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Shop.Building
{
    /// <summary>
    /// A player's building: placing what was chosen in the build menu, and picking things up again. The owner aims a
    /// preview; the host checks and carries out every change.
    /// </summary>
    public class PlayerBuilder : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;
        private const float PlayerRadius = 0.3f;
        private const float Turn = 15f;
        private const float FineTurn = 5f;

        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private Transform aim;
        [SerializeField] private PlacementPreview preview;
        [SerializeField] private DocumentLabel hint;
        [SerializeField] private InputActionReference rotate;
        [SerializeField] private InputActionReference place;
        [SerializeField] private InputActionReference cancel;
        [SerializeField] private InputActionReference pickUp;

        private BuildArea _area;
        private BusinessAccount _account;
        private ShopDirt _dirt;
        // Whether dirt was in the way when the hint was last written.
        private bool _onDirt;
        // Whether the item being placed could be paid for when the hint was last written.
        private bool _affordable;
        private int _selected;
        private float _yaw;
        private bool _inside;

        public bool IsPlacing { get; private set; }

        /// True where building is possible: inside the shop with paws not busy with anything else.
        public bool CanOpenMenu => IsOwner && _inside && (IsPlacing || hands.IsFree);

        /// The shop's money in cents, which building is paid from.
        public int Balance => _account != null ? _account.Balance : 0;

        /// How many hours a day's running costs are billed as.
        public int BilledHoursPerDay => _account != null ? _account.Config.BilledHoursPerDay : 0;

        /// Whether there is money enough to build an item.
        public bool CanAfford(PlaceableSO item)
        {
            return BusinessAccount.CanAfford(Balance, item.Price);
        }

        private void Awake()
        {
            preview.Hide();
        }

        private void Update()
        {
            if (!IsOwner || _area == null) return;

            bool inside = _area.Contains(transform.position);
            if (inside != _inside)
            {
                _inside = inside;
                SetPlacing(IsPlacing && inside);
            }

            if (!player.AcceptsInput) return;

            if (pickUp.action.WasPressedThisFrame() && CanOpenMenu && TryAim(out RaycastHit hit))
            {
                RequestPickUpAt(hit.collider);
            }

            if (!IsPlacing) return;

            if (cancel.action.WasPressedThisFrame())
            {
                StopPlacing();
                return;
            }

            UpdatePlacing();
        }

        private void OnEnable()
        {
            hands.Changed += ShowHint;
        }

        private void OnDisable()
        {
            hands.Changed -= ShowHint;
        }

        public override void OnStartServer()
        {
            _area = FindAnyObjectByType<BuildArea>();
            _account = FindAnyObjectByType<BusinessAccount>();
            _dirt = FindAnyObjectByType<ShopDirt>();
        }

        public override void OnStartClient()
        {
            if (!IsOwner) return;

            _area = FindAnyObjectByType<BuildArea>();
            _account = FindAnyObjectByType<BusinessAccount>();
            _dirt = FindAnyObjectByType<ShopDirt>();
            rotate.action.Enable();
            place.action.Enable();
            cancel.action.Enable();
            pickUp.action.Enable();
            ShowHint();
        }

        /// Starts placing an item from the catalog, if building is possible here.
        public void StartPlacing(int item)
        {
            if (!CanOpenMenu) return;

            _selected = item;
            SetPlacing(true);
        }

        public void StopPlacing()
        {
            if (IsPlacing)
            {
                SetPlacing(false);
            }
        }

        private void SetPlacing(bool placing)
        {
            IsPlacing = placing;
            _onDirt = false;
            if (placing)
            {
                hands.TryTake(HandUse.Building);
            }
            else
            {
                hands.Release(HandUse.Building);
            }

            preview.Hide();
            ShowHint();
        }

        private void ShowHint()
        {
            if (!IsOwner) return;

            if (IsPlacing)
            {
                PlaceableSO item = catalog.Items[_selected];
                _affordable = CanAfford(item);
                string cost = _affordable ? Money.Format(item.Price) : $"{Money.Format(item.Price)}, not enough Fins";
                string running = item.RunningCosts.Describe(BilledHoursPerDay);
                if (running.Length > 0)
                {
                    cost = $"{cost}; runs at {running}";
                }

                string turning = item.GoesOnWall ? string.Empty : "R rotate (Shift: fine)   ";
                hint.Text = $"Placing: {item.DisplayName} ({cost})\n"
                    + $"Click place   {turning}Right click cancel   B menu   X pick up";
                if (_onDirt)
                {
                    hint.Text = $"Mop the floor first\n{hint.Text}";
                }
            }
            else
            {
                hint.Text = CanOpenMenu ? "B: build menu   X: pick up" : string.Empty;
            }
        }

        private bool TryAim(out RaycastHit hit)
        {
            return Physics.Raycast(aim.position, aim.forward, out hit, catalog.Reach, AimMask,
                QueryTriggerInteraction.Collide);
        }

        private void UpdatePlacing()
        {
            // The money is shared, so it can change under a player who is still aiming.
            if (CanAfford(catalog.Items[_selected]) != _affordable)
            {
                ShowHint();
            }

            if (rotate.action.WasPressedThisFrame())
            {
                // Shift for finer turns.
                bool fine = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                _yaw = Mathf.Repeat(_yaw + (fine ? FineTurn : Turn), 360f);
            }

            if (!TryAim(out RaycastHit hit))
            {
                preview.Hide();
                return;
            }

            PlaceableSO item = catalog.Items[_selected];
            if (item.GoesInShelfSlot)
            {
                AimAtSlot(item, hit);
            }
            else if (item.GoesOnWall)
            {
                AimAtWall(item, hit);
            }
            else
            {
                AimAtFloor(item, hit.point);
            }
        }

        private void AimAtSlot(PlaceableSO item, RaycastHit hit)
        {
            if (!hit.collider.TryGetComponent(out ShelfSlot slot) || !(slot.Shelf is TankShelf shelf))
            {
                preview.Show(item, hit.point, Quaternion.identity, false, false);
                return;
            }

            Transform spot = shelf.GetSlot(slot.Index);
            bool free = shelf.IsFree(slot.Index) && _affordable;
            preview.Show(item, spot.position, spot.rotation, free, false);
            if (free && place.action.WasPressedThisFrame())
            {
                RequestPlaceInSlot(_selected, shelf, slot.Index);
            }
        }

        private void AimAtWall(PlaceableSO item, RaycastHit hit)
        {
            bool allowed = WallPlace.TryPlace(_area, item.Size, hit.point, hit.normal, out Vector3 position,
                out Quaternion rotation) && _affordable;
            preview.Show(item, position, rotation, allowed, false);
            if (allowed && place.action.WasPressedThisFrame())
            {
                RequestPlaceOnWall(_selected, hit.point, hit.normal);
            }
        }

        private void AimAtFloor(PlaceableSO item, Vector3 point)
        {
            bool fits = _area.TryPlace(point, item.Size, _yaw, out Vector3 position,
                out Quaternion rotation) && ClearSpace.IsClear(item.Size, position, rotation);
            bool onDirt = _dirt.AnyUnder(item.Size, position, rotation);
            if (onDirt != _onDirt)
            {
                _onDirt = onDirt;
                ShowHint();
            }

            bool allowed = fits && !onDirt && _affordable;
            preview.Show(item, position, rotation, allowed, true);
            if (allowed && place.action.WasPressedThisFrame())
            {
                RequestPlaceOnFloor(_selected, point, _yaw);
            }
        }

        private void RequestPickUpAt(Collider target)
        {
            NetworkObject placed = target.GetComponentInParent<NetworkObject>();
            if (placed != null && placed.TryGetComponent(out IPickUpRule rule) && rule.CanPickUp)
            {
                RequestPickUp(placed);
            }
        }

        // Remote players have no active collider on the host, so they are checked by position.
        private bool IsStoodOn(Vector3 size, Vector3 position, Quaternion rotation)
        {
            Quaternion toLocal = Quaternion.Inverse(rotation);
            foreach (NetworkConnection connection in ServerManager.Clients.Values)
            {
                if (connection.FirstObject == null) continue;

                Vector3 local = toLocal * (connection.FirstObject.transform.position - position);
                if (Mathf.Abs(local.x) < size.x * 0.5f + PlayerRadius
                    && Mathf.Abs(local.z) < size.z * 0.5f + PlayerRadius)
                {
                    return true;
                }
            }

            return false;
        }

        [ServerRpc]
        private void RequestPlaceOnFloor(int index, Vector3 point, float yaw)
        {
            if (index < 0 || index >= catalog.Items.Count) return;

            PlaceableSO item = catalog.Items[index];
            if (item.GoesInShelfSlot || item.GoesOnWall) return;
            if (!catalog.IsWithinReach(transform.position, point)) return;
            if (float.IsNaN(yaw) || float.IsInfinity(yaw)) return;
            if (!_area.TryPlace(point, item.Size, Mathf.Repeat(yaw, 360f), out Vector3 position,
                out Quaternion rotation)) return;
            if (!ClearSpace.IsClear(item.Size, position, rotation) || IsStoodOn(item.Size, position, rotation)) return;
            // Or furniture could be used to hide dirt.
            if (_dirt.AnyUnder(item.Size, position, rotation)) return;
            // Paid last, so that nothing is charged for a request refused for another reason.
            if (!_account.TrySpend(item.Price)) return;

            ServerManager.Spawn(Instantiate(item.Prefab, position, rotation));
        }

        [ServerRpc]
        private void RequestPlaceOnWall(int index, Vector3 point, Vector3 normal)
        {
            if (index < 0 || index >= catalog.Items.Count) return;

            PlaceableSO item = catalog.Items[index];
            if (!item.GoesOnWall || !catalog.IsWithinReach(transform.position, point)) return;
            if (!WallPlace.TryPlace(_area, item.Size, point, normal, out Vector3 position,
                out Quaternion rotation)) return;
            if (!_account.TrySpend(item.Price)) return;

            ServerManager.Spawn(Instantiate(item.Prefab, position, rotation));
        }

        [ServerRpc]
        private void RequestPlaceInSlot(int index, TankShelf shelf, int slot)
        {
            if (index < 0 || index >= catalog.Items.Count || shelf == null) return;

            PlaceableSO item = catalog.Items[index];
            if (!item.GoesInShelfSlot || slot < 0 || slot >= shelf.SlotCount) return;
            if (!shelf.IsFree(slot) || !catalog.IsWithinReach(transform.position, shelf.transform.position)) return;
            if (!_account.TrySpend(item.Price)) return;

            Transform spot = shelf.GetSlot(slot);
            NetworkObject placed = Instantiate(item.Prefab, spot.position, spot.rotation);
            ServerManager.Spawn(placed);
            shelf.Occupy(slot, placed.GetComponent<ShelfItem>());
        }

        [ServerRpc]
        private void RequestPickUp(NetworkObject placed)
        {
            // Spawned is checked so that two players picking up at once are not both refunded.
            if (placed == null || !placed.IsSpawned) return;
            if (!catalog.IsWithinReach(transform.position, placed.transform.position)) return;
            if (!placed.TryGetComponent(out IPickUpRule rule) || !rule.CanPickUp) return;

            if (placed.TryGetComponent(out ShelfItem item) && item.Shelf != null)
            {
                item.Shelf.Release(item);
            }

            if (placed.TryGetComponent(out PlacedItem built))
            {
                _account.Add(built.Item.Price);
            }

            ServerManager.Despawn(placed);
        }
    }
}
