using CatQuarium.Shop.Building;
using CatQuarium.Player;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Player.Interaction
{
    /// The local player's interact button: acts on what they look at, and says what it will do.
    public class PlayerInteractor : MonoBehaviour
    {
        private const int AimMask = 1 << 0;

        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerHands hands;
        [SerializeField] private Transform aim;
        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private InputActionReference interact;
        [SerializeField] private DocumentLabel hint;

        private Collider _aimed;
        private IInteractable _target;
        private string _shown;

        public FirstPersonController Player => player;
        public PlayerHands Hands => hands;

        /// While set, the button goes here wherever the player looks: an open screen, or a carried object.
        public IInteractable Override { get; set; }

        /// What the player is looking at and the button would act on. Null while it is overridden or input is off.
        public IInteractable Target => Override == null && player.AcceptsInput ? FindTarget() : null;

        private void OnEnable()
        {
            interact.action.Enable();
            // Started rather than performed: the shared action asks for a hold, and this reacts to the press.
            interact.action.started += OnInteract;
        }

        private void Update()
        {
            string prompt = Override != null ? Override.GetPrompt(this) : Target?.GetPrompt(this);
            if (prompt == _shown) return;

            _shown = prompt;
            hint.Text = prompt ?? string.Empty;
        }

        private void OnDisable()
        {
            interact.action.started -= OnInteract;
        }

        private IInteractable FindTarget()
        {
            // Triggers count only if they can be interacted with; the rest are looked straight through.
            if (!TryAim(QueryTriggerInteraction.Collide, out IInteractable target, out bool trigger)) return null;
            if (target == null && trigger)
            {
                TryAim(QueryTriggerInteraction.Ignore, out target, out _);
            }

            return target;
        }

        private bool TryAim(QueryTriggerInteraction triggers, out IInteractable target, out bool trigger)
        {
            target = null;
            trigger = false;
            if (!Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, catalog.Reach, AimMask, triggers))
            {
                return false;
            }

            if (hit.collider != _aimed)
            {
                _aimed = hit.collider;
                _target = _aimed.GetComponentInParent<IInteractable>();
            }

            target = _target;
            trigger = hit.collider.isTrigger;
            return true;
        }

        private void OnInteract(InputAction.CallbackContext context)
        {
            if (Override != null)
            {
                Override.Interact(this);
                return;
            }

            if (!player.AcceptsInput) return;

            IInteractable target = FindTarget();
            if (target != null && target.GetPrompt(this) != null)
            {
                target.Interact(this);
            }
        }
    }
}
