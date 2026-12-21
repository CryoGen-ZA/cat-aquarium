using CatQuarium.Player.Interaction;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using CatQuarium.Core.UI;
using CatQuarium.Environment.Vehicles;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// A delivered crate. It either rests where the host put it, or follows the player carrying it.
    /// </summary>
    public class StockCrate : NetworkBehaviour, IInteractable
    {
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly Color EmptyColour = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color ParcelColour = new Color(0.72f, 0.5f, 0.25f);

        [SerializeField] private ProductCatalogSO catalog;
        [SerializeField] private Collider body;
        [SerializeField] private Renderer band;
        [SerializeField] private DocumentLabel[] labels;

        private readonly SyncVar<SpotStock> _contents = new SyncVar<SpotStock>();
        private readonly SyncVar<NetworkObject> _holder = new SyncVar<NetworkObject>();
        private readonly SyncVar<Vector3> _restPosition = new SyncVar<Vector3>();
        private readonly SyncVar<float> _restYaw = new SyncVar<float>();

        private readonly SyncVar<bool> _parcel = new SyncVar<bool>();
        private readonly SyncVar<string> _destination = new SyncVar<string>();
        private readonly SyncVar<NetworkObject> _bike = new SyncVar<NetworkObject>();

        private PlayerCarrier _carrier;
        private Bicycle _loadedOn;
        private string _prompt;

        public SpotStock Contents => _contents.Value;
        public bool IsEmpty => Contents.IsEmpty;

        /// The product held, or null while the crate is empty.
        public ProductSO Product => Contents.IsEmpty ? null : catalog.Products[Contents.Product];
        public bool IsHeld => _holder.Value != null;
        /// A delivery parcel: it holds no stock, and is not shelved, binned or saved.
        public bool IsParcel => _parcel.Value;
        /// Where a parcel is going.
        public string Destination => _destination.Value;
        /// The player carrying it, or null.
        public NetworkObject Holder => _holder.Value;
        /// The bicycle a parcel is loaded on, or null.
        public Bicycle LoadedOn => _loadedOn;

        private void Awake()
        {
            _contents.OnChange += (previous, next, asServer) => ShowContents();
            _holder.OnChange += (previous, next, asServer) => FollowHolder();
            _restPosition.OnChange += (previous, next, asServer) => Rest();
            _parcel.OnChange += (previous, next, asServer) => ShowContents();
            _destination.OnChange += (previous, next, asServer) => ShowContents();
            _bike.OnChange += (previous, next, asServer) => FollowBike();
        }

        private void LateUpdate()
        {
            if (_loadedOn != null)
            {
                Transform seat = _loadedOn.ParcelSeat;
                transform.SetPositionAndRotation(seat.position, seat.rotation);
                return;
            }

            if (_carrier == null) return;

            Transform point = _carrier.HoldPoint;
            transform.SetPositionAndRotation(point.position, Quaternion.Euler(0f, point.eulerAngles.y, 0f));
        }

        public override void OnStartServer()
        {
            // Yaw first: setting the position moves the crate, using whatever yaw there is by then.
            _restYaw.Value = transform.eulerAngles.y;
            _restPosition.Value = transform.position;
        }

        public override void OnStartClient()
        {
            ShowContents();
            FollowHolder();
            FollowBike();
            DeliveryArea.NotifyChanged();
        }

        public override void OnStopServer()
        {
            if (_loadedOn != null)
            {
                _loadedOn.ClearLoad();
            }
        }

        public override void OnStopNetwork()
        {
            Attach(null);
            DeliveryArea.NotifyChanged();
        }

        public string GetPrompt(PlayerInteractor who)
        {
            return !IsHeld && who.Hands.IsFree ? _prompt : null;
        }

        public void Interact(PlayerInteractor who)
        {
            who.Player.GetComponent<PlayerCarrier>().RequestPickUp(this);
        }

        /// Fills or empties the crate. Host only.
        [Server]
        public void SetContents(SpotStock contents)
        {
            _contents.Value = contents;
            ShowContents();
        }

        /// Makes this crate a parcel for a door. Host only.
        [Server]
        public void MakeParcel(string destination)
        {
            _destination.Value = destination;
            _parcel.Value = true;
            ShowContents();
        }

        /// Puts a held parcel on a bicycle's seat, if there is room. Host only.
        [Server]
        public bool LoadOn(Bicycle bicycle)
        {
            if (!IsParcel || !bicycle.TryLoad()) return false;

            _holder.Value = null;
            FollowHolder();
            _bike.Value = bicycle.NetworkObject;
            FollowBike();
            return true;
        }

        /// Gives the crate to a player. Host only.
        [Server]
        public void PickUp(NetworkObject holder)
        {
            ClearBike();
            _holder.Value = holder;
            FollowHolder();
        }

        /// Takes the crate off whoever holds it and leaves it at a point. Host only.
        [Server]
        public void PutDown(Vector3 position, float yaw)
        {
            ClearBike();
            _restYaw.Value = yaw;
            _restPosition.Value = position;
            _holder.Value = null;
            FollowHolder();
        }

        [Server]
        private void ClearBike()
        {
            if (_loadedOn == null) return;

            _loadedOn.ClearLoad();
            _bike.Value = null;
            FollowBike();
        }

        // Reads the current value, like FollowHolder. A parcel on a bicycle can be aimed at but not bumped into.
        private void FollowBike()
        {
            NetworkObject bike = _bike.Value;
            _loadedOn = bike != null ? bike.GetComponent<Bicycle>() : null;
            body.isTrigger = _loadedOn != null;
        }

        // Reads the current value: a host is told of a change twice, the second time with stale arguments.
        private void FollowHolder()
        {
            NetworkObject holder = _holder.Value;
            Attach(holder != null ? holder.GetComponent<PlayerCarrier>() : null);
        }

        private void Attach(PlayerCarrier carrier)
        {
            if (carrier == _carrier) return;

            if (_carrier != null)
            {
                _carrier.Lose(this);
            }

            _carrier = carrier;
            body.enabled = carrier == null;
            if (carrier != null)
            {
                carrier.Gain(this);
            }
            else
            {
                Rest();
            }

            DeliveryArea.NotifyChanged();
        }

        private void Rest()
        {
            if (_carrier != null) return;

            transform.SetPositionAndRotation(_restPosition.Value, Quaternion.Euler(0f, _restYaw.Value, 0f));
        }

        private void ShowContents()
        {
            DeliveryArea.NotifyChanged();

            ProductSO product = Product;
            string text = IsParcel ? $"Parcel\n{Destination}"
                : product == null ? "Empty" : $"{product.DisplayName}\n{Contents.Count}";
            foreach (DocumentLabel label in labels)
            {
                label.Text = text;
            }

            _prompt = IsParcel ? $"{{Interact}}: pick up the parcel for {Destination}"
                : product == null ? "{Interact}: pick up empty crate"
                : $"{{Interact}}: pick up {product.DisplayName} crate ({Contents.Count})";
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColour, IsParcel ? ParcelColour : product == null ? EmptyColour : product.Colour);
            band.SetPropertyBlock(properties);
        }
    }
}
