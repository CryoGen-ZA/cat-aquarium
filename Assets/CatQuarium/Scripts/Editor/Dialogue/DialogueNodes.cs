using System;
using CatQuarium.Core.Dialogue;
using Unity.GraphToolkit.Editor;

namespace CatQuarium.Editor.Dialogue
{
    /// A node that can be reached from another one.
    [Serializable]
    public abstract class DialogueNode : Node
    {
        public const string In = "in";
        public const string Next = "next";

        protected T Read<T>(string option)
        {
            return GetNodeOptionByName(option).TryGetValue(out T value) ? value : default;
        }

        protected static void AddIn(IPortDefinitionContext context)
        {
            context.AddInputPort(In).WithDisplayName(string.Empty)
                .WithConnectorUI(PortConnectorUI.Arrowhead).Build();
        }

        protected static void AddOut(IPortDefinitionContext context, string name, string label)
        {
            context.AddOutputPort(name).WithDisplayName(label).WithCapacity(PortCapacity.Single)
                .WithConnectorUI(PortConnectorUI.Arrowhead).Build();
        }
    }

    /// Where the conversation begins. A graph has exactly one.
    [Serializable]
    [UseWithGraph(typeof(DialogueGraph))]
    [Node("Dialogue", null, "Start")]
    public class StartNode : DialogueNode
    {
        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            AddOut(context, Next, "First line");
        }
    }

    /// Something a character says, with up to three answers for the player. Each filled-in answer gets its own output.
    [Serializable]
    [UseWithGraph(typeof(DialogueGraph))]
    [Node("Dialogue", null, "Line")]
    public class LineNode : DialogueNode
    {
        public const string SpeakerOption = "speaker";
        public const string TextOption = "text";

        public DialogueCharacterSO Speaker => Read<DialogueCharacterSO>(SpeakerOption);
        public string Text => Read<string>(TextOption);

        /// The answers' options and outputs are named by their letters.
        public static string Letter(int choice)
        {
            return ((char)('A' + choice)).ToString();
        }

        public string Choice(int choice)
        {
            return Read<string>(Letter(choice));
        }

        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<DialogueCharacterSO>(SpeakerOption).WithDisplayName("Speaker").Build();
            context.AddOption<string>(TextOption).WithDisplayName("Text")
                .WithTooltip("What they say. Words in {braces} are filled in by the character's script.")
                .AsTextArea(3, 8).Delayed().Build();
            for (int i = 0; i < DialogueSO.MaxChoices; i++)
            {
                context.AddOption<string>(Letter(i)).WithDisplayName("Choice " + Letter(i))
                    .WithTooltip("An answer the player can give. Leave empty for none.").Delayed().Build();
            }
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            AddIn(context);
            bool asks = false;
            for (int i = 0; i < DialogueSO.MaxChoices; i++)
            {
                if (string.IsNullOrWhiteSpace(Choice(i))) continue;

                asks = true;
                AddOut(context, Letter(i), Letter(i));
            }

            if (!asks)
            {
                AddOut(context, Next, "Next");
            }
        }
    }

    /// Tells the character's script that the conversation got here, by name.
    [Serializable]
    [UseWithGraph(typeof(DialogueGraph))]
    [Node("Dialogue", null, "Event")]
    public class EventNode : DialogueNode
    {
        public const string NameOption = "event";

        public string EventName => Read<string>(NameOption);

        protected override void OnDefineOptions(IOptionDefinitionContext context)
        {
            context.AddOption<string>(NameOption).WithDisplayName("Event")
                .WithTooltip("The name the character's script listens for, such as Accept.").Delayed().Build();
        }

        protected override void OnDefinePorts(IPortDefinitionContext context)
        {
            AddIn(context);
            AddOut(context, Next, "Next");
        }
    }
}
