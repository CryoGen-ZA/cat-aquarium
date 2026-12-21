using CatQuarium.Environment.Day;
using CatQuarium.Player.Interaction;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop
{
    /// <summary>
    /// The sign by the door that says whether the shop is open. Shared by everyone; the host owns it.
    /// The shop is open only on the day it was opened and until night falls, and cannot be opened again before morning.
    /// </summary>
    public class ShopSign : NetworkBehaviour, IInteractable
    {
        private const float TurnDegreesPerSecond = 540f;

        [SerializeField] private DayCycle cycle;
        [Tooltip("Turns to show the other face: open at no turn, closed at half a turn.")]
        [SerializeField] private Transform board;
        [Tooltip("How far the board hangs from the wall at rest, and half its width, which it needs to turn.")]
        [SerializeField] private float standOff;
        [SerializeField] private float halfWidth;

        // The day the shop was opened, or 0 once closed.
        private readonly SyncVar<int> _openedOn = new SyncVar<int>();

        private float _angle;

        /// Whether the shop is open for business. Meaningful once spawned.
        public bool IsOpen => IsOpenOn(_openedOn.Value, cycle.Clock.day, cycle.IsNight);

        private void Update()
        {
            float target = TargetAngle();
            if (!IsSpawned || Mathf.Approximately(_angle, target)) return;

            Turn(Mathf.MoveTowards(_angle, target, TurnDegreesPerSecond * Time.deltaTime));
        }

        public override void OnStartServer()
        {
            _openedOn.Value = 0;
        }

        public override void OnStartClient()
        {
            // Whoever joins sees the sign as it is, not turning to it.
            Turn(TargetAngle());
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (cycle.IsNight) return "Closed until morning";

            return IsOpen ? "{Interact}: close the shop" : "{Interact}: open the shop";
        }

        public void Interact(PlayerInteractor who)
        {
            if (cycle.IsNight) return;

            // What is wanted rather than "flip", so two players pressing together do not undo each other.
            RequestOpen(!IsOpen);
        }

        /// Asks the host to open or close the shop.
        [ServerRpc(RequireOwnership = false)]
        public void RequestOpen(bool open)
        {
            Restore(open);
        }

        /// Opens or closes the shop for today. It stays closed if asked to open at night. Host only.
        [Server]
        public void Restore(bool open)
        {
            _openedOn.Value = open && !cycle.IsNight ? cycle.Clock.day : 0;
        }

        /// Whether a shop opened on one day (0 for not opened) is open now.
        public static bool IsOpenOn(int openedOn, int today, bool night)
        {
            return !night && openedOn > 0 && openedOn == today;
        }

        private float TargetAngle()
        {
            return IsOpen ? 0f : 180f;
        }

        // The board comes out from the wall as it turns, to keep its edge clear of it.
        private void Turn(float angle)
        {
            _angle = angle;
            board.localRotation = Quaternion.Euler(0f, angle, 0f);
            Vector3 position = board.localPosition;
            position.z = standOff + Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)) * halfWidth;
            board.localPosition = position;
        }
    }
}
