using System.Collections.Generic;
using System.Linq;
using CatQuarium.Core.Dialogue;
using CatQuarium.Editor.Dialogue;
using NUnit.Framework;
using Unity.GraphToolkit.Editor;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class DialogueGraphTests
    {
        private const string GraphPath = "Assets/DialogueGraphTest.dialogue";

        private DialogueGraph _graph;
        private DialogueCharacterSO _speaker;

        [SetUp]
        public void SetUp()
        {
            _graph = GraphDatabase.CreateGraph<DialogueGraph>(GraphPath);
            _speaker = AssetDatabase.LoadAssetAtPath<DialogueCharacterSO>(
                AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:DialogueCharacterSO")[0]));
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(GraphPath);
        }

        [Test]
        public void ChoicesAndEventsBecomeSteps()
        {
            StartNode start = Add(new StartNode());
            LineNode ask = AddLine("Well?", "Yes", "No");
            EventNode accept = Add(new EventNode());
            Set(accept, EventNode.NameOption, "Accept");
            LineNode bye = AddLine("Bye.");
            Link(start, DialogueNode.Next, ask);
            Link(ask, "A", accept);
            Link(ask, "B", bye);
            Link(accept, DialogueNode.Next, bye);

            DialogueCompiler compiler = new DialogueCompiler(_graph);
            CollectionAssert.IsEmpty(compiler.Problems.Select(problem => problem.Message));
            DialogueSO dialogue = compiler.Build();
            DialogueStep first = dialogue.Steps[dialogue.Start];
            Assert.AreEqual("Well?", first.Text);
            Assert.AreEqual(_speaker, first.Speaker);
            CollectionAssert.AreEqual(new[] { "Yes", "No" }, first.Choices.Select(choice => choice.Text));
            DialogueStep sent = dialogue.Steps[first.Choices[0].Next];
            Assert.AreEqual("Accept", sent.EventName);
            Assert.AreEqual("Bye.", dialogue.Steps[sent.Next].Text);
            Assert.AreEqual(sent.Next, first.Choices[1].Next);
            Assert.AreEqual(DialogueSO.End, dialogue.Steps[sent.Next].Next);
            Object.DestroyImmediate(dialogue);
        }

        [Test]
        public void ALineHasOneOutputForEachChoiceOrElseNext()
        {
            CollectionAssert.AreEqual(new[] { "next" }, Outputs(AddLine("Bye.")));
            CollectionAssert.AreEqual(new[] { "A", "B" }, Outputs(AddLine("Well?", "Yes", "No")));
        }

        [Test]
        public void ASkippedChoiceIsAnError()
        {
            Link(Add(new StartNode()), DialogueNode.Next, AddLine("Well?", "Yes", "", "Maybe"));
            Assert.IsTrue(new DialogueCompiler(_graph).HasErrors);
        }

        [Test]
        public void AGraphNeedsOneStart()
        {
            Assert.IsTrue(new DialogueCompiler(_graph).HasErrors);
            Link(Add(new StartNode()), DialogueNode.Next, AddLine("Hello."));
            Assert.IsFalse(new DialogueCompiler(_graph).HasErrors);
            Add(new StartNode());
            Assert.IsTrue(new DialogueCompiler(_graph).HasErrors);
        }

        [Test]
        public void EventsInACircleAreAnError()
        {
            EventNode first = Add(new EventNode());
            EventNode second = Add(new EventNode());
            Set(first, EventNode.NameOption, "First");
            Set(second, EventNode.NameOption, "Second");
            Link(Add(new StartNode()), DialogueNode.Next, first);
            Link(first, DialogueNode.Next, second);
            Link(second, DialogueNode.Next, first);
            Assert.IsTrue(new DialogueCompiler(_graph).HasErrors);
        }

        [Test]
        public void AnUnreachedLineIsLeftOutWithAWarning()
        {
            Link(Add(new StartNode()), DialogueNode.Next, AddLine("Hello."));
            AddLine("Lost.");
            DialogueCompiler compiler = new DialogueCompiler(_graph);
            Assert.IsFalse(compiler.HasErrors);
            Assert.AreEqual(1, compiler.Problems.Count);
            DialogueSO dialogue = compiler.Build();
            Assert.AreEqual(1, dialogue.Steps.Count);
            Object.DestroyImmediate(dialogue);
        }

        [Test]
        public void EveryDialogueInTheGameIsComplete()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSO", new[] { "Assets/CatQuarium" });
            Assert.IsNotEmpty(guids);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                DialogueCompiler compiler = new DialogueCompiler(GraphDatabase.LoadGraph<DialogueGraph>(path));
                CollectionAssert.IsEmpty(compiler.Problems.Select(problem => problem.Message), path);
                Assert.IsNotEmpty(AssetDatabase.LoadAssetAtPath<DialogueSO>(path).Steps, path);
            }
        }

        private T Add<T>(T node) where T : Node
        {
            _graph.AddNode(node);
            return node;
        }

        private LineNode AddLine(string text, params string[] choices)
        {
            LineNode line = Add(new LineNode());
            line.GetNodeOptionByName(LineNode.SpeakerOption).TrySetValue(_speaker);
            Set(line, LineNode.TextOption, text);
            for (int i = 0; i < choices.Length; i++)
            {
                Set(line, LineNode.Letter(i), choices[i]);
            }

            return line;
        }

        private void Link(Node from, string port, Node to)
        {
            Assert.IsTrue(_graph.Connect(from.GetOutputPortByName(port), to.GetInputPortByName(DialogueNode.In)));
        }

        private static void Set(Node node, string option, string value)
        {
            node.GetNodeOptionByName(option).TrySetValue(value);
            // Rebuilds the outputs, which follow from the choices.
            node.DefineNode();
        }

        private static List<string> Outputs(Node node)
        {
            return node.GetOutputPorts().Select(port => port.Name).ToList();
        }
    }
}
