using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Upgrades;
using CatQuarium.Player.Interaction;
using CatQuarium.Environment.Vehicles;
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

        private StockDelivery _delivery;
        private float _nextMove;
        private (ProductShelf, int, int, int, bool, bool) _shown;

        public StockCrate Held { get; private set; }
        public Transform HoldPoint => holdPoint;

        private void Update()
        {
            if (!IsOwner || Held == null || !player.AcceptsInput) return;

            ProductShelf shelf = null;
            int spot = 0;
            bool bin = false;
            bool bike = false;
            if (Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                    QueryTriggerInteraction.Collide))
            {
                if (hit.collider.TryGetComponent(out ShelfSlot slot) && slot.Shelf is ProductShelf aimed)
                {
                    shelf = aimed;
                    spot = slot.Index;
                }
                else
                {
                    bin = hit.collider.GetComponentInParent<CrateBin>() != null;
                    bike = hit.collider.GetComponentInParent<Bicycle>() != null;
                }
            }

            ShowHint(shelf, spot, bin, bike);
            if (shelf != null && !Held.IsParcel)
            {
                MoveWhileHeld(shelf, spot);
            }
        }

        public override void OnStartServer()
        {
            _delivery = FindAnyObjectByType<StockDelivery>();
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

            if (!Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, building.Reach, AimMask,
                    QueryTriggerInteraction.Ignore)) return;

            Bicycle bicycle = hit.collider.GetComponentInParent<Bicycle>();
            if (bicycle != null)
            {
                if (Held.IsParcel)
                {
                    RequestLoad(bicycle);
                }
            }
            else if (hit.collider.GetComponentInParent<CrateBin>() != null)
            {
                if (Held.IsEmpty && !Held.IsParcel)
                {
                    RequestTrash();
                }
            }
            else if (ClearSpace.IsRestingSurface(hit, true))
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
                ShowHint(null, 0, false, false);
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
        /// <param name="hasSpot">Whether the next truck has room for another crate.</param>
        /// <param name="price">Cents the crate costs.</param>
        /// <param name="balance">Cents held.</param>
        public static string OrderRefusal(bool hasSpot, int price, int balance)
        {
            if (!hasSpot) return "No room";
            return BusinessAccount.CanAfford(balance, price) ? null : "Not enough Fins";
        }

        /// Whether the shop's upgrades let it order a product.
        public static bool IsUnlocked(ProductSO product)
        {
            BusinessUpgrades upgrades = BusinessUpgrades.Instance;
            int level = upgrades != null ? upgrades.Level(UpgradeKind.StockRange) : 0;
            return level >= product.UnlockLevel;
        }

        /// Asks the host to order a crate of a product, paid for by the business. It comes on the next truck.
        [ServerRpc]
        public void RequestOrder(int product)
        {
            if (product < 0 || product >= products.Products.Count) return;
            if (_delivery == null || !_delivery.CanOrder || !IsUnlocked(products.Products[product])) return;

            BusinessAccount account = FindAnyObjectByType<BusinessAccount>();
            if (account == null || !account.TrySpend(products.Products[product].CratePrice)) return;

            _delivery.TryOrder(product);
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

        /// Puts the held parcel on a bicycle's passenger seat, if it is free and within reach.
        [ServerRpc]
        private void RequestLoad(Bicycle bicycle)
        {
            if (Held == null || !Held.IsParcel || bicycle == null || !bicycle.IsSpawned) return;
            if (!building.IsWithinReach(transform.position, bicycle.transform.position)) return;

            Held.LoadOn(bicycle);
        }

        /// Throws the held crate away, if it is empty and a bin is within reach.
        [ServerRpc]
        private void RequestTrash()
        {
            if (Held == null || !Held.IsEmpty || Held.IsParcel) return;

            foreach (Collider found in Physics.OverlapSphere(transform.position, building.Reach, AimMask,
                         QueryTriggerInteraction.Collide))
            {
                CrateBin bin = found.GetComponentInParent<CrateBin>();
                if (bin == null || !building.IsWithinReach(transform.position, bin.transform.position)) continue;

                StockCrate crate = Held;
                crate.PutDown(crate.transform.position, 0f);
                ServerManager.Despawn(crate.NetworkObject);
                return;
            }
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
            if (Held == null || Held.IsParcel || shelf == null || spot < 0 || spot >= shelf.SpotCount) return;
            if (!building.IsWithinReach(transform.position, shelf.transform.position)) return;

            SpotStock crate = Held.Contents;
            SpotStock shelved = shelf.GetStock(spot);
            SpotStock source = toShelf ? crate : shelved;
            if (source.IsEmpty) return;

            ProductSO moving = products.Products[source.Product];
            bool moved = toShelf
                ? SpotStock.TryMove(ref crate, ref shelved, moving.PerSpot)
                : SpotStock.TryMove(ref shelved, ref crate, moving.PerCrate);
            if (!moved) return;

            // An emptied crate stays, ready to take items back off a shelf or to be thrown away.
            shelf.SetStock(spot, shelved);
            Held.SetContents(crate);
        }

        private void ShowHint(ProductShelf shelf, int spot, bool bin, bool bike)
        {
            SpotStock crate = Held.Contents;
            SpotStock shelved = shelf != null ? shelf.GetStock(spot) : default;
            (ProductShelf, int, int, int, bool, bool) state = (shelf, spot, shelved.Count, crate.Count, bin, bike);
            if (state.Equals(_shown) && hint.Text.Length > 0) return;

            _shown = state;
            if (Held.IsParcel)
            {
                hint.Text = $"Carrying a parcel for {Held.Destination}   {{Interact}}: put down\n"
                    + (bike ? "{Interact}: load it on the bicycle" : "Aim at a bicycle to load it on the back seat");
                return;
            }

            string carrying = crate.IsEmpty
                ? "Carrying an empty crate"
                : $"Carrying {Held.Product.DisplayName} ({crate.Count})";
            if (bin)
            {
                hint.Text = crate.IsEmpty
                    ? $"{carrying}   {{Interact}}: throw away"
                    : $"{carrying}\nOnly empty crates go in the bin";
            }
            else if (shelf == null)
            {
                hint.Text = carrying + "   {Interact}: put down\nAim at a product shelf to "
                    + (crate.IsEmpty ? "take items back" : "unload");
            }
            else if (!shelved.IsEmpty && !crate.IsEmpty && shelved.Product != crate.Product)
            {
                hint.Text = $"{carrying}   {{Interact}}: put down\n"
                    + $"This spot holds {products.Products[shelved.Product].DisplayName}";
            }
            else if (crate.IsEmpty && shelved.IsEmpty)
            {
                hint.Text = $"{carrying}   {{Interact}}: put down\nThis spot is empty";
            }
            else
            {
                ProductSO product = crate.IsEmpty ? products.Products[shelved.Product] : Held.Product;
                hint.Text = $"{carrying}\nSpot {shelved.Count}/{product.PerSpot}"
                    + "   Hold {place}: stock   Hold {cancel}: take back   {Interact}: put down";
            }
        }
    }
}
