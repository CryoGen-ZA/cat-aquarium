using CatQuarium.Player;
using FishNet.Connection;
using FishNet.Object;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Building
{
    /// <summary>
    /// A player's building: placing what was chosen in the build menu, and picking things up again. The owner aims a
    /// preview; the host checks and carries out every change.
    /// </summary>
    public class PlayerBuilder : NetworkBehaviour
    {
        private const int AimMask = 1 << 0;
        private const float PlayerRadius = 0.3f;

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
        private int _selected;
        private int _quarterTurns;
        private bool _inside;

        public bool IsPlacing { get; private set; }

        /// True where building is possible: inside the shop with paws not busy with anything else.
        public bool CanOpenMenu => IsOwner && _inside && (IsPlacing || hands.IsFree);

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
        }

        public override void OnStartClient()
        {
            if (!IsOwner) return;

            _area = FindAnyObjectByType<BuildArea>();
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
                hint.Text = $"Placing: {catalog.Items[_selected].DisplayName}\n"
                    + "Click place   R rotate   Right click cancel   B menu   X pick up";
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
            if (rotate.action.WasPressedThisFrame())
            {
                _quarterTurns = (_quarterTurns + 1) % 4;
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
            bool free = shelf.IsFree(slot.Index);
            preview.Show(item, spot.position, spot.rotation, free, false);
            if (free && place.action.WasPressedThisFrame())
            {
                RequestPlaceInSlot(_selected, shelf, slot.Index);
            }
        }

        private void AimAtFloor(PlaceableSO item, Vector3 point)
        {
            bool allowed = _area.TrySnap(point, item.Size, _quarterTurns, out Vector3 position,
                out Quaternion rotation) && ClearSpace.IsClear(item.Size, position, rotation);
            preview.Show(item, position, rotation, allowed, true);
            if (allowed && place.action.WasPressedThisFrame())
            {
                RequestPlaceOnFloor(_selected, point, _quarterTurns);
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
        private void RequestPlaceOnFloor(int index, Vector3 point, int quarterTurns)
        {
            if (index < 0 || index >= catalog.Items.Count) return;

            PlaceableSO item = catalog.Items[index];
            if (item.GoesInShelfSlot || !catalog.IsWithinReach(transform.position, point)) return;
            if (!_area.TrySnap(point, item.Size, quarterTurns, out Vector3 position, out Quaternion rotation)) return;
            if (!ClearSpace.IsClear(item.Size, position, rotation) || IsStoodOn(item.Size, position, rotation)) return;

            ServerManager.Spawn(Instantiate(item.Prefab, position, rotation));
        }

        [ServerRpc]
        private void RequestPlaceInSlot(int index, TankShelf shelf, int slot)
        {
            if (index < 0 || index >= catalog.Items.Count || shelf == null) return;

            PlaceableSO item = catalog.Items[index];
            if (!item.GoesInShelfSlot || slot < 0 || slot >= shelf.SlotCount) return;
            if (!shelf.IsFree(slot) || !catalog.IsWithinReach(transform.position, shelf.transform.position)) return;

            Transform spot = shelf.GetSlot(slot);
            NetworkObject placed = Instantiate(item.Prefab, spot.position, spot.rotation);
            ServerManager.Spawn(placed);
            shelf.Occupy(slot, placed.GetComponent<ShelfItem>());
        }

        [ServerRpc]
        private void RequestPickUp(NetworkObject placed)
        {
            if (placed == null || !catalog.IsWithinReach(transform.position, placed.transform.position)) return;
            if (!placed.TryGetComponent(out IPickUpRule rule) || !rule.CanPickUp) return;

            if (placed.TryGetComponent(out ShelfItem item) && item.Shelf != null)
            {
                item.Shelf.Release(item);
            }

            ServerManager.Despawn(placed);
        }
    }
}
