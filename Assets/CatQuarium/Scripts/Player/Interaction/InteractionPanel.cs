using CatQuarium.Player;
using UnityEngine;

namespace CatQuarium.Player.Interaction
{
    /// A screen opened by interacting with something, and closed by pressing the button again unless overridden.
    public abstract class InteractionPanel : PlayerMenu, IInteractable
    {
        [SerializeField] private PlayerInteractor interactor;

        protected PlayerInteractor Interactor => interactor;

        public string GetPrompt(PlayerInteractor who)
        {
            return null;
        }

        public virtual void Interact(PlayerInteractor who)
        {
            Close();
        }

        protected bool TryOpenPanel()
        {
            if (!TryOpen()) return false;

            interactor.Override = this;
            return true;
        }

        protected override void OnClosed()
        {
            interactor.Override = null;
        }
    }
}
