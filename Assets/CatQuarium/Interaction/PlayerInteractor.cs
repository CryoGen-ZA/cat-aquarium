using CatQuarium.Building;
using CatQuarium.Player;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Interaction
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

        private void OnEnable()
        {
            interact.action.Enable();
            // Started rather than performed: the shared action asks for a hold, and this reacts to the press.
            interact.action.started += OnInteract;
        }

        private void Update()
        {
            string prompt = Override != null ? Override.GetPrompt(this)
                : player.AcceptsInput ? FindTarget()?.GetPrompt(this) : null;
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
            if (!Physics.Raycast(aim.position, aim.forward, out RaycastHit hit, catalog.Reach, AimMask,
                    QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            if (hit.collider != _aimed)
            {
                _aimed = hit.collider;
                _target = _aimed.GetComponentInParent<IInteractable>();
            }

            return _target;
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
