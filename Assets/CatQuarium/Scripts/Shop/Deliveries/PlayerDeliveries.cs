using CatQuarium.Environment.Vehicles;
using CatQuarium.Player;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Stock;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Deliveries
{
    /// <summary>
    /// The job one player has taken. The host times it and pays out when the player arrives at the door on a bicycle.
    /// </summary>
    public class PlayerDeliveries : NetworkBehaviour
    {
        [SerializeField] private DeliverySO config;
        [SerializeField] private PlayerRider rider;
        [SerializeField] private PlayerCarrier carrier;
        [SerializeField] private UIDocument document;

        private readonly SyncVar<int> _stop = new SyncVar<int>(-1);
        private readonly SyncVar<int> _pay = new SyncVar<int>();
        private readonly SyncVar<int> _secondsLeft = new SyncVar<int>();
        private readonly SyncVar<float> _limit = new SyncVar<float>();

        private readonly SyncVar<NetworkObject> _parcel = new SyncVar<NetworkObject>();

        private float _acceptedAt;
        private Label _hint;
        private string _text;

        public bool HasJob => _stop.Value >= 0;
        public int StopIndex => _stop.Value;
        public DeliverySO Config => config;
        /// Whether a job can be taken now: none held, and both paws free for the parcel.
        public bool CanTakeJob => !HasJob && carrier.Held == null && rider.Mounted == null;

        private void Update()
        {
            if (IsServerInitialized && HasJob)
            {
                Tick();
            }

            if (IsOwner)
            {
                ShowHint();
            }
        }

        public override void OnStopServer()
        {
            Finish();
        }

        /// Gives the player a job and its parcel. Host only; false if they cannot take one.
        [Server]
        public bool TryAccept(DeliveryJob job, StockCrate parcel)
        {
            if (HasJob) return false;

            _parcel.Value = parcel.NetworkObject;
            _pay.Value = job.Pay;
            _limit.Value = job.Limit;
            _acceptedAt = Time.time;
            _secondsLeft.Value = DeliveryRules.SecondsLeft(0f, job.Limit);
            _stop.Value = job.Stop;
            return true;
        }

        /// Asks the host to drop the job.
        [ServerRpc]
        public void RequestAbandon()
        {
            Finish();
        }

        // Ends the job and takes its parcel away.
        [Server]
        private void Finish()
        {
            NetworkObject parcel = _parcel.Value;
            _parcel.Value = null;
            _stop.Value = -1;
            if (parcel != null && parcel.IsSpawned)
            {
                ServerManager.Despawn(parcel);
            }
        }

        [Server]
        private void Tick()
        {
            float elapsed = Time.time - _acceptedAt;
            int left = DeliveryRules.SecondsLeft(elapsed, _limit.Value);
            if (left != _secondsLeft.Value)
            {
                _secondsLeft.Value = left;
            }

            DeliveryStop stop = DeliveryStop.Get(_stop.Value);
            NetworkObject parcelObject = _parcel.Value;
            if (stop == null || parcelObject == null || !parcelObject.IsSpawned)
            {
                // The door or the parcel is gone, so the job cannot be done.
                Finish();
                return;
            }

            StockCrate parcel = parcelObject.GetComponent<StockCrate>();
            bool carried = parcel.Holder == NetworkObject;
            bool onMyBicycle = parcel.LoadedOn != null && parcel.LoadedOn == rider.Mounted;
            if (!DeliveryRules.IsDelivered(parcel.transform.position, stop.transform.position, config.DoorRadius,
                    carried, onMyBicycle)) return;

            int tip = DeliveryRules.Tip(_pay.Value, elapsed, _limit.Value, config.MaxTip);
            int pay = _pay.Value;
            string where = stop.StopName;
            FindAnyObjectByType<BusinessAccount>().Add(pay + tip);
            Finish();
            Delivered(Owner, pay, tip, where);
        }

        [TargetRpc]
        private void Delivered(FishNet.Connection.NetworkConnection target, int pay, int tip, string stop)
        {
            _text = $"Delivered to {stop}: {Money.Format(pay)} + {Money.Format(tip)} tip";
            _shownUntil = Time.time + 4f;
        }

        private float _shownUntil;

        private void ShowHint()
        {
            _hint ??= document.rootVisualElement?.Q<Label>("deliveryHint");
            if (_hint == null) return;

            string text = string.Empty;
            if (HasJob)
            {
                DeliveryStop stop = DeliveryStop.Get(_stop.Value);
                string where = stop != null ? stop.StopName : "?";
                text = $"Deliver to {where}   {DeliveryRules.Clock(_secondsLeft.Value)}   pay {Money.Format(_pay.Value)}"
                    + "   Carry the parcel or load it on a bicycle";
            }
            else if (Time.time < _shownUntil)
            {
                text = _text;
            }

            if (_hint.text != text)
            {
                _hint.text = text;
            }
        }
    }
}
