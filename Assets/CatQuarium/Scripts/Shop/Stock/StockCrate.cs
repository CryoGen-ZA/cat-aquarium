using CatQuarium.Player.Interaction;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using CatQuarium.Core.UI;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// A delivered crate. It either rests where the host put it, or follows the player carrying it.
    /// </summary>
    public class StockCrate : NetworkBehaviour, IInteractable
    {
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        [SerializeField] private ProductCatalogSO catalog;
        [SerializeField] private Collider body;
        [SerializeField] private Renderer band;
        [SerializeField] private DocumentLabel[] labels;

        private readonly SyncVar<SpotStock> _contents = new SyncVar<SpotStock>();
        private readonly SyncVar<NetworkObject> _holder = new SyncVar<NetworkObject>();
        private readonly SyncVar<Vector3> _restPosition = new SyncVar<Vector3>();
        private readonly SyncVar<float> _restYaw = new SyncVar<float>();

        private PlayerCarrier _carrier;
        private string _prompt;

        public SpotStock Contents => _contents.Value;
        public ProductSO Product => catalog.Products[Contents.Product];
        public bool IsHeld => _holder.Value != null;

        private void Awake()
        {
            _contents.OnChange += (previous, next, asServer) => ShowContents();
            _holder.OnChange += (previous, next, asServer) => FollowHolder();
            _restPosition.OnChange += (previous, next, asServer) => Rest();
        }

        private void LateUpdate()
        {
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
            DeliveryArea.NotifyChanged();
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

        /// Gives the crate to a player. Host only.
        [Server]
        public void PickUp(NetworkObject holder)
        {
            _holder.Value = holder;
            FollowHolder();
        }

        /// Takes the crate off whoever holds it and leaves it at a point. Host only.
        [Server]
        public void PutDown(Vector3 position, float yaw)
        {
            _restYaw.Value = yaw;
            _restPosition.Value = position;
            _holder.Value = null;
            FollowHolder();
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
            if (Contents.IsEmpty) return;

            ProductSO product = Product;
            string text = $"{product.DisplayName}\n{Contents.Count}";
            foreach (DocumentLabel label in labels)
            {
                label.Text = text;
            }

            _prompt = $"E: pick up {product.DisplayName} crate ({Contents.Count})";
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColour, product.Colour);
            band.SetPropertyBlock(properties);
        }
    }
}
