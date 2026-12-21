using System.Text.RegularExpressions;
using CatQuarium.Core.Dialogue;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Player.Interaction
{
    /// The dialogue box: who is speaking, what they say, and up to three answers lettered A, B and C.
    public class DialoguePanel : InteractionPanel
    {
        private static readonly Regex Token = new Regex(@"\{(\w+)\}");

        [Tooltip("Pass-through value: 1 for A, 2 for B and 3 for C.")]
        [SerializeField] private InputActionReference choice;

        private readonly Button[] _choices = new Button[DialogueSO.MaxChoices];
        private readonly Label[] _choiceTexts = new Label[DialogueSO.MaxChoices];

        private VisualElement _portrait;
        private Label _name;
        private Label _text;
        private Label _hint;
        private VisualElement _choiceList;
        private DialogueSession _session;
        private IDialogueHost _host;

        protected override string PanelName => "dialoguePanel";

        private void OnEnable()
        {
            _portrait = Panel.Q("dialoguePortrait");
            _name = Panel.Q<Label>("dialogueName");
            _text = Panel.Q<Label>("dialogueText");
            _hint = Panel.Q<Label>("dialogueHint");
            _choiceList = Panel.Q("dialogueChoices");
            for (int i = 0; i < _choices.Length; i++)
            {
                int position = i;
                _choices[i] = Panel.Q<Button>("dialogueChoice" + (char)('A' + i));
                _choices[i].clickable = new Clickable(() => Choose(position));
                _choiceTexts[i] = _choices[i].Q<Label>(className: "dialogue__choice-text");
            }

            choice.action.Enable();
            choice.action.performed += OnChoice;
            Hide();
        }

        private void Update()
        {
            if (_host != null && !_host.CanTalk)
            {
                Close();
            }
        }

        private void OnDisable()
        {
            choice.action.performed -= OnChoice;
            Forget();
        }

        /// Starts a conversation, unless another screen is open. Returns whether it started.
        public bool Open(DialogueSO dialogue, IDialogueHost host)
        {
            if (!TryOpenPanel()) return false;

            _host = host;
            _session = new DialogueSession(dialogue);
            ShowMove();
            return true;
        }

        /// Goes on to the next line. A question waits for an answer instead.
        public override void Interact(PlayerInteractor who)
        {
            if (_session != null && _session.Advance())
            {
                ShowMove();
            }
        }

        /// Goes on like the interact button, as leaving part way would skip the events still to come.
        public override void OnBack()
        {
            Interact(Interactor);
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Forget();
        }

        private void Forget()
        {
            IDialogueHost host = _host;
            _session = null;
            _host = null;
            host?.OnDialogueClosed();
        }

        private void OnChoice(InputAction.CallbackContext context)
        {
            // Letting go of the key reports zero, which is no choice.
            Choose(Mathf.RoundToInt(context.ReadValue<float>()) - 1);
        }

        private void Choose(int position)
        {
            if (_session != null && _session.Choose(position))
            {
                ShowMove();
            }
        }

        private void ShowMove()
        {
            DialogueSession session = _session;
            IDialogueHost host = _host;
            if (session.Line == null)
            {
                Close();
            }
            else
            {
                ShowLine(session.Line);
            }

            // After the screen has moved on, so that an event can open another one.
            foreach (string eventName in session.Events)
            {
                host.OnDialogueEvent(eventName, Interactor);
            }
        }

        private void ShowLine(DialogueStep line)
        {
            Sprite portrait = line.Speaker.Portrait;
            _portrait.style.backgroundImage = portrait != null
                ? new StyleBackground(portrait) : new StyleBackground(StyleKeyword.Null);
            _name.text = line.Speaker.Title;
            _text.text = Fill(line.Text);
            for (int i = 0; i < _choices.Length; i++)
            {
                bool used = i < line.Choices.Length;
                // The first stays shown inside the hidden list: a button hidden itself could not take focus in time.
                _choices[i].EnableInClassList("hidden", !used && i > 0);
                _choiceTexts[i].text = used ? Fill(line.Choices[i].Text) : string.Empty;
            }

            bool asks = line.Choices.Length > 0;
            _choiceList.EnableInClassList("hidden", !asks);
            _hint.EnableInClassList("hidden", asks);
            _hint.text = line.Next == DialogueSO.End ? "{Interact} to close" : "{Interact} to continue";
            if (asks)
            {
                // Next update: a screen shown this frame cannot take focus yet.
                _choices[0].schedule.Execute(_choices[0].Focus);
            }
        }

        private string Fill(string text)
        {
            return Token.Replace(text, match => _host.Resolve(match.Groups[1].Value) ?? match.Value);
        }
    }
}
