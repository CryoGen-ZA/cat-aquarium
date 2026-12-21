using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// A shopkeeper who stands in a town shop and talks. It is part of the scene on every machine and keeps no state that
    /// others need to see, so it uses no network object.
    /// </summary>
    public class ShopNpc : MonoBehaviour, IInteractable, IDialogueHost
    {
        [SerializeField] private ShopNpcSO config;

        private string _prompt;

        public ShopNpcSO Config => config;
        public bool CanTalk => this != null;

        public string GetPrompt(PlayerInteractor who)
        {
            return _prompt ??= $"{{Interact}}: talk to {config.Character.DisplayName}";
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<DialoguePanel>().Open(config.Dialogue, this);
        }

        public string Resolve(string token)
        {
            return null;
        }

        public void OnDialogueEvent(string eventName, PlayerInteractor who)
        {
            Debug.LogWarning($"{name}: nothing acts on the dialogue event \"{eventName}\".", this);
        }

        private void OnValidate()
        {
            if (config == null)
            {
                Debug.LogError($"{name}: needs its shop NPC config.", this);
            }
        }
    }
}
