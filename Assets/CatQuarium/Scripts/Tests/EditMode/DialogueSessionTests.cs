using CatQuarium.Core.Dialogue;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatQuarium.Tests.EditMode
{
    public class DialogueSessionTests
    {
        private const int End = DialogueSO.End;

        private DialogueSO _dialogue;

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_dialogue);
        }

        [Test]
        public void LinesFollowOnUntilTheEnd()
        {
            DialogueSession session = Begin(Line("one", 1), Line("two", End));
            Assert.AreEqual("one", session.Line.Text);
            Assert.IsTrue(session.Advance());
            Assert.AreEqual("two", session.Line.Text);
            Assert.IsTrue(session.Advance());
            Assert.IsNull(session.Line);
            Assert.IsFalse(session.Advance());
        }

        [Test]
        public void AQuestionWaitsForAnAnswer()
        {
            DialogueSession session = Begin(Line("ask", End, To(1), To(2)), Line("a", End), Line("b", End));
            Assert.IsFalse(session.Advance());
            Assert.AreEqual("ask", session.Line.Text);
            Assert.IsTrue(session.Choose(1));
            Assert.AreEqual("b", session.Line.Text);
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void AnAnswerThatIsNotThereDoesNothing(int choice)
        {
            DialogueSession session = Begin(Line("ask", End, To(1), To(1)), Line("a", End));
            Assert.IsFalse(session.Choose(choice));
            Assert.AreEqual("ask", session.Line.Text);
        }

        [Test]
        public void AnAnswerLeadingNowhereEndsIt()
        {
            DialogueSession session = Begin(Line("ask", End, To(End)));
            Assert.IsTrue(session.Choose(0));
            Assert.IsNull(session.Line);
        }

        [Test]
        public void EventsArePassedInOrderAndOnlyOnce()
        {
            DialogueSession session = Begin(Line("one", 1), DialogueStep.Event("First", 2),
                DialogueStep.Event("Second", 3), Line("two", End));
            CollectionAssert.IsEmpty(session.Events);
            session.Advance();
            Assert.AreEqual("two", session.Line.Text);
            CollectionAssert.AreEqual(new[] { "First", "Second" }, session.Events);
            session.Advance();
            CollectionAssert.IsEmpty(session.Events);
        }

        [Test]
        public void EventsLeadingRoundInACircleEndIt()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("circle"));
            DialogueSession session = Begin(DialogueStep.Event("First", 1), DialogueStep.Event("Second", 0));
            Assert.IsNull(session.Line);
            CollectionAssert.IsEmpty(session.Events);
        }

        [Test]
        public void AnEmptyDialogueIsOverAtOnce()
        {
            _dialogue = DialogueSO.Create(End);
            Assert.IsNull(new DialogueSession(_dialogue).Line);
        }

        private DialogueSession Begin(params DialogueStep[] steps)
        {
            _dialogue = DialogueSO.Create(0, steps);
            return new DialogueSession(_dialogue);
        }

        private static DialogueStep Line(string text, int next, params DialogueChoice[] choices)
        {
            return DialogueStep.Line(null, text, next, choices);
        }

        private static DialogueChoice To(int next)
        {
            return new DialogueChoice { Text = "answer", Next = next };
        }
    }
}
