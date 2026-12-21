using CatQuarium.Shop.Building;
using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using CatQuarium.Core.UI;
using CatQuarium.Shop.Upgrades;
using FishNet.Object;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Environment.Vehicles
{
    /// A player on a bicycle: getting on and off, the controls, and the camera. The host decides who sits where.
    public class PlayerRider : NetworkBehaviour, IInteractable
    {
        private const float DismountSide = 0.9f;

        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private DocumentLabel hint;
        [Tooltip("The cat other players see on foot.")]
        [SerializeField] private GameObject model;
        [SerializeField] private VehicleFollowCamera view;
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference brake;
        [SerializeField] private InputActionReference sprint;

        private BikeSeat _seat;
        private Vector3 _eyePosition;
        private Quaternion _eyeRotation;

        public Bicycle Mounted { get; private set; }

        /// How much faster a bicycle goes with this player driving.
        public float BikeBoost => upgrades.Value(UpgradeKind.BikeSpeed, 1f);

        // The owner travels with the bicycle, which keeps their position right for everyone and for reach checks.
        private void LateUpdate()
        {
            if (!IsOwner || Mounted == null) return;

            transform.SetPositionAndRotation(Mounted.transform.position,
                Quaternion.Euler(0f, Mounted.transform.eulerAngles.y, 0f));
            if (_seat == BikeSeat.Passenger)
            {
                Vector2 limits = Mounted.Config.PassengerPitchLimits;
                player.ClampPitch(limits.x, limits.y);
                view.Yaw = player.LookYaw;
                view.Pitch = player.LookPitch;
            }
        }

        public override void OnStartServer()
        {
            if (BicycleStand.Instance != null)
            {
                BicycleStand.Instance.Add();
            }
        }

        // A player who leaves frees their seat, and takes a bicycle's worth with them.
        public override void OnStopServer()
        {
            if (Mounted != null && Mounted.IsSpawned)
            {
                Mounted.Dismount(NetworkObject);
            }

            if (BicycleStand.Instance != null)
            {
                BicycleStand.Instance.RemoveOne();
            }
        }

        /// What the driver is asking of the bicycle.
        public void ReadControls(out float throttle, out float steer, out float brakeAmount, out bool hard)
        {
            Vector2 input = player.MenuOpen ? Vector2.zero : move.action.ReadValue<Vector2>();
            throttle = input.y;
            steer = input.x;
            brakeAmount = !player.MenuOpen && brake.action.IsPressed() ? 1f : 0f;
            hard = sprint.action.IsPressed();
        }

        // The riding hint covers getting off, keeping the middle of the view clear.
        public string GetPrompt(PlayerInteractor who)
        {
            return null;
        }

        public void Interact(PlayerInteractor who)
        {
            if (!player.AcceptsInput) return;

            RequestDismount();
        }

        /// Asks the host to put this player on a bicycle.
        [ServerRpc]
        public void RequestMount(Bicycle bicycle)
        {
            if (bicycle == null || !bicycle.IsSpawned || bicycle.IsFull) return;
            if (Mounted != null || !hands.IsFree) return;
            if (!building.IsWithinReach(transform.position, bicycle.transform.position)) return;

            bicycle.Mount(NetworkObject);
        }

        /// Asks the host to bring the empty bicycles back to the stand.
        [ServerRpc]
        public void RequestRecall()
        {
            BicycleStand stand = BicycleStand.Instance;
            if (stand == null || !building.IsWithinReach(transform.position, stand.transform.position)) return;

            stand.Recall();
        }

        /// Called by a bicycle this player now sits on, on every machine.
        public void Gain(Bicycle bicycle, BikeSeat seat)
        {
            Mounted = bicycle;
            _seat = seat;
            hands.TryTake(HandUse.Riding);
            model.SetActive(false);
            if (!IsOwner) return;

            interactor.Override = this;
            _eyePosition = view.transform.localPosition;
            _eyeRotation = view.transform.localRotation;
            player.Sit(bicycle.transform.eulerAngles.y);
            view.Orbit = seat == BikeSeat.Passenger;
            view.Follow(bicycle.transform, bicycle.Config);
            hint.Text = seat == BikeSeat.Driver
                ? "{Move} ride   {Brake} brake   {Sprint} pedal hard   {Interact} get off"
                : "Riding on the back   {Look} look   {Interact} get off";
        }

        /// Called by a bicycle this player has left, on every machine.
        public void Lose(Bicycle bicycle)
        {
            if (Mounted != bicycle) return;

            Mounted = null;
            hands.Release(HandUse.Riding);
            model.SetActive(!IsOwner);
            if (!IsOwner) return;

            interactor.Override = null;
            view.Follow(null, null);
            view.transform.localPosition = _eyePosition;
            view.transform.localRotation = _eyeRotation;
            hint.Text = string.Empty;

            // Driver steps off to the left, passenger to the right.
            Transform bike = bicycle.transform;
            float side = _seat == BikeSeat.Driver ? -DismountSide : DismountSide;
            Vector3 ground = bike.position + Vector3.up * 0.2f;
            player.Stand(ground + bike.right * side, ground - bike.right * side, bike.eulerAngles.y);
        }

        [ServerRpc]
        private void RequestDismount()
        {
            if (Mounted != null)
            {
                Mounted.Dismount(NetworkObject);
            }
        }
    }
}
