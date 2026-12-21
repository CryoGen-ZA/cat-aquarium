using System.Collections.Generic;
using CatQuarium.Core.Dialogue;
using Unity.GraphToolkit.Editor;

namespace CatQuarium.Editor.Dialogue
{
    /// Something wrong with a dialogue graph, and the node it is about, if any.
    public readonly struct DialogueProblem
    {
        public readonly string Message;
        public readonly DialogueNode Node;
        /// Errors stop the dialogue being built; the rest are warnings.
        public readonly bool IsError;

        public DialogueProblem(string message, DialogueNode node, bool isError)
        {
            Message = message;
            Node = node;
            IsError = isError;
        }
    }

    /// Checks a dialogue graph and turns it into the steps the game runs.
    public class DialogueCompiler
    {
        private readonly List<DialogueProblem> _problems = new List<DialogueProblem>();
        // Only the nodes the conversation can reach, in the order they are found.
        private readonly List<DialogueNode> _reached = new List<DialogueNode>();
        private readonly Dictionary<DialogueNode, int> _positions = new Dictionary<DialogueNode, int>();
        private readonly StartNode _start;

        public IReadOnlyList<DialogueProblem> Problems => _problems;
        public bool HasErrors { get; private set; }

        public DialogueCompiler(Graph graph)
        {
            List<DialogueNode> nodes = new List<DialogueNode>();
            foreach (INode node in graph.GetNodes())
            {
                if (!(node is DialogueNode dialogueNode)) continue;

                nodes.Add(dialogueNode);
                if (!(dialogueNode is StartNode start)) continue;

                if (_start == null)
                {
                    _start = start;
                }
                else
                {
                    Error("There is already a Start node.", start);
                }
            }

            if (_start == null)
            {
                Error("Add a Start node.", null);
                return;
            }

            Reach(Target(_start, DialogueNode.Next));
            for (int i = 0; i < _reached.Count; i++)
            {
                foreach (IPort port in _reached[i].GetOutputPorts())
                {
                    Reach(Target(port));
                }
            }

            if (_reached.Count == 0)
            {
                Error("Connect Start to the first line.", _start);
            }

            foreach (DialogueNode node in nodes)
            {
                Check(node);
            }
        }

        /// Builds the dialogue. Only call this when there are no errors.
        public DialogueSO Build()
        {
            DialogueStep[] steps = new DialogueStep[_reached.Count];
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = _reached[i] is LineNode line
                    ? BuildLine(line)
                    : DialogueStep.Event(((EventNode)_reached[i]).EventName.Trim(), After(_reached[i]));
            }

            return DialogueSO.Create(After(_start), steps);
        }

        private DialogueStep BuildLine(LineNode line)
        {
            List<DialogueChoice> choices = new List<DialogueChoice>();
            for (int i = 0; i < DialogueSO.MaxChoices; i++)
            {
                string text = line.Choice(i);
                if (string.IsNullOrWhiteSpace(text)) continue;

                choices.Add(new DialogueChoice { Text = text.Trim(), Next = Position(Target(line, LineNode.Letter(i))) });
            }

            int next = choices.Count > 0 ? DialogueSO.End : After(line);
            return DialogueStep.Line(line.Speaker, line.Text.Trim(), next, choices.ToArray());
        }

        private void Check(DialogueNode node)
        {
            if (node is StartNode) return;

            if (!_positions.ContainsKey(node))
            {
                _problems.Add(new DialogueProblem("Nothing leads here, so it is left out.", node, false));
                return;
            }

            if (node is LineNode line)
            {
                CheckLine(line);
            }
            else if (node is EventNode sent)
            {
                if (string.IsNullOrWhiteSpace(sent.EventName))
                {
                    Error("Name the event.", node);
                }

                if (LoopsThroughEvents(node))
                {
                    Error("These events lead round in a circle with no line between them.", node);
                }
            }
        }

        private void CheckLine(LineNode line)
        {
            if (line.Speaker == null)
            {
                Error("Choose who is speaking.", line);
            }

            if (string.IsNullOrWhiteSpace(line.Text))
            {
                Error("Write what they say.", line);
            }

            bool gap = false;
            for (int i = 0; i < DialogueSO.MaxChoices; i++)
            {
                bool empty = string.IsNullOrWhiteSpace(line.Choice(i));
                if (!empty && gap)
                {
                    Error($"Fill in the choices before {LineNode.Letter(i)} first.", line);
                    return;
                }

                gap |= empty;
            }
        }

        private bool LoopsThroughEvents(DialogueNode from)
        {
            DialogueNode node = from;
            for (int i = 0; i < _reached.Count; i++)
            {
                node = Target(node, DialogueNode.Next);
                if (node == from) return true;
                if (!(node is EventNode)) return false;
            }

            return false;
        }

        private void Reach(DialogueNode node)
        {
            if (node == null || _positions.ContainsKey(node)) return;

            _positions.Add(node, _reached.Count);
            _reached.Add(node);
        }

        private int After(DialogueNode node)
        {
            return Position(Target(node, DialogueNode.Next));
        }

        private int Position(DialogueNode node)
        {
            return node == null ? DialogueSO.End : _positions[node];
        }

        private static DialogueNode Target(DialogueNode node, string port)
        {
            return Target(node.GetOutputPortByName(port));
        }

        private static DialogueNode Target(IPort port)
        {
            return port?.FirstConnectedPort?.GetNode() as DialogueNode;
        }

        private void Error(string message, DialogueNode node)
        {
            HasErrors = true;
            _problems.Add(new DialogueProblem(message, node, true));
        }
    }
}
