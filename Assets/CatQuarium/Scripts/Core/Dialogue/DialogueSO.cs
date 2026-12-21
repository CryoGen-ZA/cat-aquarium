using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Core.Dialogue
{
    /// A conversation, built from a dialogue graph file when Unity imports it. Edit the graph, not this.
    public class DialogueSO : ScriptableObject
    {
        /// In place of a step's position: the conversation is over.
        public const int End = -1;

        public const int MaxChoices = 3;

        [SerializeField] private int start = End;
        [SerializeField] private DialogueStep[] steps = Array.Empty<DialogueStep>();

        public int Start => start;
        public IReadOnlyList<DialogueStep> Steps => steps;

        public static DialogueSO Create(int start, params DialogueStep[] steps)
        {
            DialogueSO dialogue = CreateInstance<DialogueSO>();
            dialogue.start = start;
            dialogue.steps = steps;
            return dialogue;
        }
    }
}
