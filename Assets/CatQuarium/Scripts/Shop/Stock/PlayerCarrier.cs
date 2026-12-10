using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Building;
using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using FishNet.Object;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// A player's handling of stock: ordering, carrying crates and filling shelves. The host checks every request.
    /// </summary>
    public class PlayerCarrier : NetworkBehaviour, IInteractable
    {
        private const int AimMask = 1 << 0;

        [SerializeField] private ProductCatalogSO products;
        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Transform aim;
        [SerializeField] private Transform holdPoint;
        [SerializeField] private DocumentLabel hint;
        [SerializeField] private InputActionReference stock;
        [SerializeField] private InputActionReference takeBack;

        private DeliveryArea _delivery;
        private float _nextMove;
        private (ProductShelf, int, int, int) _shown;

        public StockCrate Held { get; private set; }
        public Transform HoldPoint => holdPoint;

        private void Update()
        {
            if (!IsOwner || Held == null || !player.AcceptsInput) return;

            ProductShelf shelf = null;
            int spot = 0;
            if (Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                    QueryTriggerInteraction.Collide)
                && hit.collider.TryGetComponent(out ShelfSlot slot) && slot.Shelf is ProductShelf aimed)
            {
                shelf = aimed;
                spot = slot.Index;
            }

            ShowHint(shelf, spot);
            if (shelf != null)
            {
                MoveWhileHeld(shelf, spot);
            }
        }

        public override void OnStartServer()
        {
            _delivery = FindAnyObjectByType<DeliveryArea>();
        }

        public override void OnStartClient()
        {
            if (!IsOwner) return;

            stock.action.Enable();
            takeBack.action.Enable();
        }

        // A player who leaves drops their crate where they stood.
        public override void OnStopServer()
        {
            if (Held != null && Held.IsSpawned)
            {
                Held.PutDown(transform.position, transform.eulerAngles.y);
            }
        }

        // The carry hint covers putting down, keeping the middle of the view clear.
        public string GetPrompt(PlayerInteractor who)
        {
            return null;
        }

        public void Interact(PlayerInteractor who)
        {
            if (!player.AcceptsInput) return;

            if (Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                    QueryTriggerInteraction.Ignore) && ClearSpace.IsRestingSurface(hit, true))
            {
                RequestPutDown(hit.point);
            }
        }

        /// Called by a crate that is now held by this player, on every machine.
        public void Gain(StockCrate crate)
        {
            Held = crate;
            hands.TryTake(HandUse.Carrying);
            if (IsOwner)
            {
                interactor.Override = this;
                _shown = default;
                ShowHint(null, 0);
            }
        }

        /// Called by a crate this player no longer holds, on every machine.
        public void Lose(StockCrate crate)
        {
            if (Held != crate) return;

            Held = null;
            hands.Release(HandUse.Carrying);
            if (IsOwner)
            {
                interactor.Override = null;
                hint.Text = string.Empty;
            }
        }

        /// <summary>
        /// Why a crate cannot be ordered, or null if it can.
        /// </summary>
        /// <param name="hasSpot">Whether a delivery spot is free.</param>
        /// <param name="price">Cents the crate costs.</param>
        /// <param name="balance">Cents held.</param>
        public static string OrderRefusal(bool hasSpot, int price, int balance)
        {
            if (!hasSpot) return "No room";
            return BusinessAccount.CanAfford(balance, price) ? null : "Not enough Fins";
        }

        /// Asks the host to deliver a crate of a product, paid for by the business.
        [ServerRpc]
        public void RequestOrder(int product)
        {
            if (product < 0 || product >= products.Products.Count) return;
            if (!_delivery.TryFindFreeSpot(products.CrateSize, out Transform spot)) return;

            BusinessAccount account = FindAnyObjectByType<BusinessAccount>();
            if (account == null || !account.TrySpend(products.Products[product].CratePrice)) return;

            NetworkObject delivered = Instantiate(products.CratePrefab, spot.position, spot.rotation);
            ServerManager.Spawn(delivered);
            delivered.GetComponent<StockCrate>()
                .SetContents(new SpotStock(product, products.Products[product].PerCrate));
        }

        /// Asks the host for a resting crate.
        [ServerRpc]
        public void RequestPickUp(StockCrate crate)
        {
            if (Held != null || crate == null || crate.IsHeld) return;
            if (!building.IsWithinReach(transform.position, crate.transform.position)) return;

            crate.PickUp(NetworkObject);
        }

        [ServerRpc]
        private void RequestPutDown(Vector3 point)
        {
            if (Held == null || !building.IsWithinReach(transform.position, point)) return;
            float yaw = transform.eulerAngles.y;
            if (!ClearSpace.TryFindRestingPlace(point, ref yaw, out Vector3 resting)) return;
            if (!ClearSpace.IsClear(products.CrateSize, resting, Quaternion.Euler(0f, yaw, 0f))) return;

            Held.PutDown(resting, yaw);
        }

        private void MoveWhileHeld(ProductShelf shelf, int spot)
        {
            bool filling = stock.action.IsPressed();
            if ((!filling && !takeBack.action.IsPressed()) || Time.time < _nextMove) return;

            _nextMove = Time.time + products.UnloadInterval;
            RequestMove(shelf, spot, filling);
        }

        [ServerRpc]
        private void RequestMove(ProductShelf shelf, int spot, bool toShelf)
        {
            if (Held == null || shelf == null || spot < 0 || spot >= shelf.SpotCount) return;
            if (!building.IsWithinReach(transform.position, shelf.transform.position)) return;

            SpotStock crate = Held.Contents;
            SpotStock shelved = shelf.GetStock(spot);
            bool moved = toShelf
                ? SpotStock.TryMove(ref crate, ref shelved, products.Products[crate.Product].PerSpot)
                : SpotStock.TryMove(ref shelved, ref crate, Held.Product.PerCrate);
            if (!moved) return;

            shelf.SetStock(spot, shelved);
            StockCrate held = Held;
            held.SetContents(crate);
            if (crate.IsEmpty)
            {
                held.PutDown(held.transform.position, 0f);
                ServerManager.Despawn(held.NetworkObject);
            }
        }

        private void ShowHint(ProductShelf shelf, int spot)
        {
            SpotStock crate = Held.Contents;
            SpotStock shelved = shelf != null ? shelf.GetStock(spot) : default;
            (ProductShelf, int, int, int) state = (shelf, spot, shelved.Count, crate.Count);
            if (state.Equals(_shown) && hint.Text.Length > 0) return;
            if (crate.IsEmpty) return;

            _shown = state;
            string carrying = $"Carrying {Held.Product.DisplayName} ({crate.Count})";
            if (shelf == null)
            {
                hint.Text = carrying + "   E: put down\nAim at a product shelf to unload";
            }
            else if (!shelved.IsEmpty && shelved.Product != crate.Product)
            {
                hint.Text = $"{carrying}   E: put down\nThis spot holds {products.Products[shelved.Product].DisplayName}";
            }
            else
            {
                hint.Text = $"{carrying}\nSpot {shelved.Count}/{Held.Product.PerSpot}"
                    + "   Hold click: stock   Hold right click: take back   E: put down";
            }
        }
    }
}
