using System.Collections.Generic;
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
    /// A player's building: placing what was chosen in the build menu, moving what is already built and selling it.
    /// The owner aims; the host checks and carries out every change.
    /// </summary>
    public class PlayerBuilder : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;
        private const float PlayerRadius = 0.3f;
        private const float Turn = 15f;
        private const float FineTurn = 5f;

        private enum Mode
        {
            None,
            Placing,
            Moving,
            Selling
        }

        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private Transform aim;
        [SerializeField] private PlacementPreview preview;
        [SerializeField] private DocumentLabel hint;
        [SerializeField] private InputActionReference rotate;
        [Tooltip("Turns by the finer step. On the keyboard, Shift does this with the usual button.")]
        [SerializeField] private InputActionReference rotateFine;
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
        private Mode _mode;
        private int _selected;
        private float _yaw;
        private bool _inside;
        // The built item being carried. It stays where it is until put down.
        private NetworkObject _moved;
        // What sell mode is aimed at, and whether it could be sold when the hint was last written.
        private PlacedItem _sellTarget;
        private bool _sellable;

        // Colliders switched off so that a moved item does not get in its own way. Aiming and the host's check keep
        // separate lists, as the host player does both.
        private readonly List<Collider> _aimHidden = new List<Collider>();
        private readonly List<Collider> _checkHidden = new List<Collider>();
        private readonly List<Collider> _found = new List<Collider>();

        /// Whether the paws are busy building: placing, moving or selling.
        public bool IsPlacing => _mode != Mode.None;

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
                if (!inside)
                {
                    SetMode(Mode.None);
                }
                else
                {
                    ShowHint();
                }
            }

            // Someone else may sell what is being carried.
            if (_mode == Mode.Moving && (_moved == null || !_moved.IsSpawned))
            {
                StopPlacing();
            }

            if (!player.AcceptsInput) return;

            if (pickUp.action.WasPressedThisFrame() && CanOpenMenu && (_mode == Mode.None || _mode == Mode.Placing))
            {
                TryStartMoving();
            }

            if (_mode == Mode.None) return;

            if (cancel.action.WasPressedThisFrame())
            {
                StopPlacing();
                return;
            }

            if (_mode == Mode.Selling)
            {
                UpdateSelling();
            }
            else
            {
                UpdatePlacing();
            }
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
            rotateFine.action.Enable();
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
            SetMode(Mode.Placing);
        }

        /// Starts sell mode, if building is possible here.
        public void StartSelling()
        {
            if (!CanOpenMenu) return;

            SetMode(Mode.Selling);
        }

        /// Ends placing, moving or selling. An item being moved stays where it was.
        public void StopPlacing()
        {
            if (IsPlacing)
            {
                SetMode(Mode.None);
            }
        }

        private void TryStartMoving()
        {
            if (!TryAim(out RaycastHit hit)) return;

            NetworkObject placed = hit.collider.GetComponentInParent<NetworkObject>();
            if (!TryGetBuilt(placed, out int index) || !placed.TryGetComponent(out IPickUpRule rule) || !rule.CanMove)
            {
                return;
            }

            _moved = placed;
            _selected = index;
            _yaw = Mathf.Repeat(placed.transform.eulerAngles.y - _area.transform.eulerAngles.y, 360f);
            SetMode(Mode.Moving);
        }

        private void SetMode(Mode mode)
        {
            _mode = mode;
            _onDirt = false;
            _sellTarget = null;
            _sellable = false;
            if (mode != Mode.Moving)
            {
                _moved = null;
            }

            if (mode != Mode.None)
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

            switch (_mode)
            {
                case Mode.Placing:
                    ShowPlacingHint();
                    break;
                case Mode.Moving:
                    PlaceableSO moving = catalog.Items[_selected];
                    hint.Text = $"Moving: {moving.DisplayName}\n"
                        + $"{{Place}} put down   {TurnHint(moving)}{{Cancel}} leave it";
                    AddDirtWarning();
                    break;
                case Mode.Selling:
                    hint.Text = $"{DescribeSale()}\n{{Place}} sell   {{Cancel}} stop   {{Build}} menu";
                    break;
                default:
                    hint.Text = CanOpenMenu ? "{Build}: build menu   {PickUp}: move" : string.Empty;
                    break;
            }
        }

        private void ShowPlacingHint()
        {
            PlaceableSO item = catalog.Items[_selected];
            _affordable = CanAfford(item);
            string cost = _affordable ? Money.Format(item.Price) : $"{Money.Format(item.Price)}, not enough Fins";
            string running = item.RunningCosts.Describe(BilledHoursPerDay);
            if (running.Length > 0)
            {
                cost = $"{cost}; runs at {running}";
            }

            hint.Text = $"Placing: {item.DisplayName} ({cost})\n"
                + $"{{Place}} place   {TurnHint(item)}{{Cancel}} cancel   {{Build}} menu   {{PickUp}} move";
            AddDirtWarning();
        }

        private static string TurnHint(PlaceableSO item)
        {
            return item.GoesOnWall ? string.Empty : "{Rotate} rotate ({RotateFine}: fine)   ";
        }

        private void AddDirtWarning()
        {
            if (_onDirt)
            {
                hint.Text = $"Mop the floor first\n{hint.Text}";
            }
        }

        private string DescribeSale()
        {
            if (_sellTarget == null) return "Sell mode: aim at an item";

            PlaceableSO item = _sellTarget.Item;
            return _sellable
                ? $"Sell {item.DisplayName} for {Money.Format(item.Price)}"
                : $"{item.DisplayName}: empty it before selling";
        }

        private void UpdateSelling()
        {
            PlacedItem target = null;
            bool sellable = false;
            if (TryAim(out RaycastHit hit))
            {
                NetworkObject placed = hit.collider.GetComponentInParent<NetworkObject>();
                if (TryGetBuilt(placed, out _))
                {
                    target = placed.GetComponent<PlacedItem>();
                    sellable = placed.TryGetComponent(out IPickUpRule rule) && rule.CanPickUp;
                }
            }

            if (target != _sellTarget || sellable != _sellable)
            {
                _sellTarget = target;
                _sellable = sellable;
                ShowHint();
            }

            if (sellable && place.action.WasPressedThisFrame())
            {
                RequestSell(target.GetComponent<NetworkObject>());
            }
        }

        // Only what the build menu offers can be moved or sold, so fixtures of the shop stay put.
        private bool TryGetBuilt(NetworkObject placed, out int index)
        {
            index = -1;
            if (placed == null || !placed.IsSpawned || !placed.TryGetComponent(out PlacedItem built)) return false;

            for (int i = 0; i < catalog.Items.Count && index < 0; i++)
            {
                if (catalog.Items[i] == built.Item)
                {
                    index = i;
                }
            }

            return index >= 0;
        }

        // Switches off an item's colliders, and those of whatever stands on it if it is a shelf.
        private void HideColliders(NetworkObject target, List<Collider> hidden)
        {
            HideOwnColliders(target, hidden);
            if (!target.TryGetComponent(out TankShelf shelf)) return;

            for (int i = 0; i < shelf.SlotCount; i++)
            {
                NetworkObject item = shelf.GetItem(i);
                if (item != null)
                {
                    HideOwnColliders(item, hidden);
                }
            }
        }

        private void HideOwnColliders(NetworkObject target, List<Collider> hidden)
        {
            target.GetComponentsInChildren(_found);
            foreach (Collider part in _found)
            {
                if (part.enabled)
                {
                    part.enabled = false;
                    hidden.Add(part);
                }
            }
        }

        private static void RestoreColliders(List<Collider> hidden)
        {
            foreach (Collider part in hidden)
            {
                part.enabled = true;
            }

            hidden.Clear();
        }

        private bool TryAim(out RaycastHit hit)
        {
            return Physics.Raycast(aim.position, aim.forward, out hit, catalog.Reach, AimMask,
                QueryTriggerInteraction.Collide);
        }

        private void UpdatePlacing()
        {
            // The money is shared, so it can change under a player who is still aiming.
            if (_mode == Mode.Placing && CanAfford(catalog.Items[_selected]) != _affordable)
            {
                ShowHint();
            }

            bool finely = rotateFine.action.WasPressedThisFrame();
            if (finely || rotate.action.WasPressedThisFrame())
            {
                bool fine = finely || Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                _yaw = Mathf.Repeat(_yaw + (fine ? FineTurn : Turn), 360f);
            }

            if (_mode == Mode.Moving)
            {
                HideColliders(_moved, _aimHidden);
                AimPreview();
                RestoreColliders(_aimHidden);
            }
            else
            {
                AimPreview();
            }
        }

        private void AimPreview()
        {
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

        // Moving costs nothing.
        private bool CanPay => _mode == Mode.Moving || _affordable;

        private void AimAtSlot(PlaceableSO item, RaycastHit hit)
        {
            if (!hit.collider.TryGetComponent(out ShelfSlot slot) || !(slot.Shelf is TankShelf shelf))
            {
                preview.Show(item, hit.point, Quaternion.identity, false, false);
                return;
            }

            Transform spot = shelf.GetSlot(slot.Index);
            bool own = _mode == Mode.Moving && shelf.GetItem(slot.Index) == _moved;
            bool free = (shelf.IsFree(slot.Index) || own) && CanPay;
            preview.Show(item, spot.position, spot.rotation, free, false);
            if (!free || !place.action.WasPressedThisFrame()) return;

            if (_mode == Mode.Moving)
            {
                RequestMoveToSlot(_moved, shelf, slot.Index);
                StopPlacing();
            }
            else
            {
                RequestPlaceInSlot(_selected, shelf, slot.Index);
            }
        }

        private void AimAtWall(PlaceableSO item, RaycastHit hit)
        {
            bool allowed = WallPlace.TryPlace(_area, item.Size, hit.point, hit.normal, out Vector3 position,
                out Quaternion rotation) && CanPay;
            preview.Show(item, position, rotation, allowed, false);
            if (!allowed || !place.action.WasPressedThisFrame()) return;

            if (_mode == Mode.Moving)
            {
                RequestMoveOnWall(_moved, hit.point, hit.normal);
                StopPlacing();
            }
            else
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

            bool allowed = fits && !onDirt && CanPay;
            preview.Show(item, position, rotation, allowed, true);
            if (!allowed || !place.action.WasPressedThisFrame()) return;

            if (_mode == Mode.Moving)
            {
                RequestMoveOnFloor(_moved, point, _yaw);
                StopPlacing();
            }
            else
            {
                RequestPlaceOnFloor(_selected, point, _yaw);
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

        // The host's rules for something standing on the floor.
        private bool CanStand(PlaceableSO item, Vector3 point, float yaw, out Vector3 position,
            out Quaternion rotation)
        {
            position = point;
            rotation = Quaternion.identity;
            if (item.GoesInShelfSlot || item.GoesOnWall) return false;
            if (!catalog.IsWithinReach(transform.position, point)) return false;
            if (float.IsNaN(yaw) || float.IsInfinity(yaw)) return false;
            if (!_area.TryPlace(point, item.Size, Mathf.Repeat(yaw, 360f), out position, out rotation)) return false;
            if (!ClearSpace.IsClear(item.Size, position, rotation) || IsStoodOn(item.Size, position, rotation))
            {
                return false;
            }

            // Or furniture could be used to hide dirt.
            return !_dirt.AnyUnder(item.Size, position, rotation);
        }

        [ServerRpc]
        private void RequestPlaceOnFloor(int index, Vector3 point, float yaw)
        {
            if (index < 0 || index >= catalog.Items.Count) return;

            PlaceableSO item = catalog.Items[index];
            if (!CanStand(item, point, yaw, out Vector3 position, out Quaternion rotation)) return;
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

        // Reach is checked where the item is going, not where it was: it can be carried across the shop.
        private bool TryGetMovable(NetworkObject placed, out PlaceableSO item)
        {
            item = null;
            if (!TryGetBuilt(placed, out int index)) return false;
            if (!placed.TryGetComponent(out IPickUpRule rule) || !rule.CanMove) return false;

            item = catalog.Items[index];
            return true;
        }

        [ServerRpc]
        private void RequestMoveOnFloor(NetworkObject placed, Vector3 point, float yaw)
        {
            if (!TryGetMovable(placed, out PlaceableSO item)) return;

            HideColliders(placed, _checkHidden);
            bool allowed = CanStand(item, point, yaw, out Vector3 position, out Quaternion rotation);
            RestoreColliders(_checkHidden);
            if (allowed)
            {
                Move(placed, position, rotation);
            }
        }

        [ServerRpc]
        private void RequestMoveOnWall(NetworkObject placed, Vector3 point, Vector3 normal)
        {
            if (!TryGetMovable(placed, out PlaceableSO item)) return;
            if (!item.GoesOnWall || !catalog.IsWithinReach(transform.position, point)) return;

            HideColliders(placed, _checkHidden);
            bool allowed = WallPlace.TryPlace(_area, item.Size, point, normal, out Vector3 position,
                out Quaternion rotation);
            RestoreColliders(_checkHidden);
            if (allowed)
            {
                Move(placed, position, rotation);
            }
        }

        [ServerRpc]
        private void RequestMoveToSlot(NetworkObject placed, TankShelf shelf, int slot)
        {
            if (!TryGetMovable(placed, out PlaceableSO item) || shelf == null) return;
            if (!item.GoesInShelfSlot || slot < 0 || slot >= shelf.SlotCount) return;
            if (!shelf.IsFree(slot) || !catalog.IsWithinReach(transform.position, shelf.transform.position)) return;
            if (!placed.TryGetComponent(out ShelfItem shelfItem)) return;

            if (shelfItem.Shelf != null)
            {
                shelfItem.Shelf.Release(shelfItem);
            }

            shelf.Occupy(slot, shelfItem);
            Transform spot = shelf.GetSlot(slot);
            Move(placed, spot.position, spot.rotation);
        }

        // The item stays the same networked object, so whatever it holds comes with it. Players who join later are
        // sent where it is now when it spawns for them.
        private void Move(NetworkObject placed, Vector3 position, Quaternion rotation)
        {
            SetPose(placed, position, rotation);
            if (!placed.TryGetComponent(out TankShelf shelf)) return;

            for (int i = 0; i < shelf.SlotCount; i++)
            {
                NetworkObject item = shelf.GetItem(i);
                if (item != null)
                {
                    Transform spot = shelf.GetSlot(i);
                    SetPose(item, spot.position, spot.rotation);
                }
            }
        }

        private void SetPose(NetworkObject placed, Vector3 position, Quaternion rotation)
        {
            placed.transform.SetPositionAndRotation(position, rotation);
            // So that the next check sees it where it now is.
            Physics.SyncTransforms();
            ShowPose(placed, position, rotation);
        }

        [ObserversRpc]
        private void ShowPose(NetworkObject placed, Vector3 position, Quaternion rotation)
        {
            if (placed != null)
            {
                placed.transform.SetPositionAndRotation(position, rotation);
            }
        }

        [ServerRpc]
        private void RequestSell(NetworkObject placed)
        {
            // Spawned is checked so that two players selling at once are not both refunded.
            if (!TryGetBuilt(placed, out int index)) return;
            if (!catalog.IsWithinReach(transform.position, placed.transform.position)) return;
            if (!placed.TryGetComponent(out IPickUpRule rule) || !rule.CanPickUp) return;

            if (placed.TryGetComponent(out ShelfItem item) && item.Shelf != null)
            {
                item.Shelf.Release(item);
            }

            _account.Add(catalog.Items[index].Price);
            ServerManager.Despawn(placed);
        }
    }
}
