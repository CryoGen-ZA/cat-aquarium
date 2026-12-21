using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Core.Dialogue
{
    /// One run through a dialogue: which line is being said, and the events passed on the way to it.
    public class DialogueSession
    {
        private readonly DialogueSO _dialogue;
        private readonly List<string> _events = new List<string>();

        /// The line being said, or null once the conversation is over.
        public DialogueStep Line { get; private set; }

        /// The events passed by the last move, in order. The next move replaces them.
        public IReadOnlyList<string> Events => _events;

        public bool HasChoices => Line != null && Line.Choices.Length > 0;

        public DialogueSession(DialogueSO dialogue)
        {
            _dialogue = dialogue;
            MoveTo(dialogue.Start);
        }

        /// Goes on to the next line. Does nothing while a choice is waiting to be made.
        public bool Advance()
        {
            if (Line == null || HasChoices) return false;

            MoveTo(Line.Next);
            return true;
        }

        /// Answers with a choice by position. Does nothing if there is no such choice.
        public bool Choose(int choice)
        {
            if (Line == null || choice < 0 || choice >= Line.Choices.Length) return false;

            MoveTo(Line.Choices[choice].Next);
            return true;
        }

        private void MoveTo(int position)
        {
            _events.Clear();
            Line = null;
            while (position != DialogueSO.End)
            {
                DialogueStep step = _dialogue.Steps[position];
                if (!step.IsEvent)
                {
                    Line = step;
                    return;
                }

                if (_events.Count == _dialogue.Steps.Count)
                {
                    Debug.LogError($"{_dialogue.name}: its events lead round in a circle.", _dialogue);
                    _events.Clear();
                    return;
                }

                _events.Add(step.EventName);
                position = step.Next;
            }
        }
    }
}
