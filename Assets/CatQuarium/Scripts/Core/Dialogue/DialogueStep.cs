using System;
using UnityEngine;

namespace CatQuarium.Core.Dialogue
{
    /// One thing the player can answer, and where that leads.
    [Serializable]
    public struct DialogueChoice
    {
        public string Text;
        /// Position of the step this leads to, or <see cref="DialogueSO.End"/>.
        public int Next;
    }

    /// One step of a dialogue: a line someone says, or an event sent to the game.
    [Serializable]
    public class DialogueStep
    {
        [SerializeField] private DialogueCharacterSO speaker;
        [SerializeField, TextArea] private string text;
        [SerializeField] private string eventName;
        [SerializeField] private DialogueChoice[] choices = Array.Empty<DialogueChoice>();
        [SerializeField] private int next = DialogueSO.End;

        public DialogueCharacterSO Speaker => speaker;
        public string Text => text;
        public string EventName => eventName;
        public DialogueChoice[] Choices => choices;
        /// The step after this one when there are no choices, or <see cref="DialogueSO.End"/>.
        public int Next => next;

        public bool IsEvent => !string.IsNullOrEmpty(eventName);

        public static DialogueStep Line(DialogueCharacterSO speaker, string text, int next,
            params DialogueChoice[] choices)
        {
            return new DialogueStep { speaker = speaker, text = text, next = next, choices = choices };
        }

        public static DialogueStep Event(string eventName, int next)
        {
            return new DialogueStep { eventName = eventName, next = next };
        }
    }
}
