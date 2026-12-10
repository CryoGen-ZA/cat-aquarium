namespace CatQuarium.Player.Interaction
{
    /// Something the interact button acts on.
    public interface IInteractable
    {
        /// What pressing the button would do, or null if nothing right now. Read every frame, so don't build it here.
        string GetPrompt(PlayerInteractor who);

        void Interact(PlayerInteractor who);
    }
}
