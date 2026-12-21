namespace CatQuarium.Player.Interaction
{
    /// Whoever a dialogue is held with. It fills in the words that change and acts on the dialogue's events.
    public interface IDialogueHost
    {
        /// Whether the conversation still makes sense. Read every frame; the dialogue closes when it turns false.
        bool CanTalk { get; }

        /// What to show for a word written as {token} in the text, or null to leave it as it is.
        string Resolve(string token);

        /// Called on the talking player's machine when the dialogue passes an event, after its screen has moved on or
        /// closed.
        void OnDialogueEvent(string eventName, PlayerInteractor who);

        /// Called on the talking player's machine once the dialogue has closed, however it ended. The last events come
        /// after it.
        void OnDialogueClosed()
        {
        }
    }
}
