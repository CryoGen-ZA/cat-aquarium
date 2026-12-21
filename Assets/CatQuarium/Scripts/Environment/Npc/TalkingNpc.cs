using System;
using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// Lets a cat with a name be talked to. The conversation runs on the talking player's machine only, so this needs no
    /// network object. Whatever moves the cat can listen for when a conversation starts and ends.
    /// </summary>
    public class TalkingNpc : MonoBehaviour, IInteractable, IDialogueHost
    {
        [SerializeField] private TalkingNpcSO config;

        private string _prompt;

        /// Raised on the talking player's machine when their conversation opens.
        public event Action TalkStarted;

        /// Raised on the talking player's machine when their conversation closes, however it ended.
        public event Action TalkEnded;

        public TalkingNpcSO Config => config;
        public bool CanTalk => this != null;

        public string GetPrompt(PlayerInteractor who)
        {
            return _prompt ??= $"{{Interact}}: talk to {config.Character.DisplayName}";
        }

        public void Interact(PlayerInteractor who)
        {
            if (who.GetComponent<DialoguePanel>().Open(config.Dialogue, this))
            {
                TalkStarted?.Invoke();
            }
        }

        public string Resolve(string token)
        {
            return null;
        }

        public void OnDialogueEvent(string eventName, PlayerInteractor who)
        {
            Debug.LogWarning($"{name}: nothing acts on the dialogue event \"{eventName}\".", this);
        }

        public void OnDialogueClosed()
        {
            TalkEnded?.Invoke();
        }

        private void OnValidate()
        {
            // The prefabs leave it empty, for each cat placed from them to fill in.
            if (config == null && gameObject.scene.IsValid())
            {
                Debug.LogError($"{name}: needs its talking NPC config.", this);
            }
        }
    }
}
