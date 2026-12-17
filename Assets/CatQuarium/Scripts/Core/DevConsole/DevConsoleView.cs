using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Core.DevConsole
{
    /// The console window: output log and input line. Lives on its own object across scenes.
    internal class DevConsoleView : MonoBehaviour
    {
        private const char ToggleCharacter = '`';
        private const string LineClass = "dev-console__line";
        private const string InputLineClass = "dev-console__line--input";
        private const string ErrorLineClass = "dev-console__line--error";

        private readonly List<string> _history = new();
        private DevConsoleSettingsSO _settings;
        private InputAction _toggle;
        private VisualElement _window;
        private ScrollView _log;
        private TextField _input;
        private int _historyIndex;

        internal static void Create()
        {
            var settings = Resources.Load<DevConsoleSettingsSO>(DevConsoleSettingsSO.ResourceName);
            if (settings == null || settings.PanelSettings == null || settings.StyleSheet == null)
            {
                Debug.LogError($"[DevConsole] Resources/{DevConsoleSettingsSO.ResourceName} is missing or incomplete.");
                return;
            }

            var host = new GameObject("Developer Console");
            DontDestroyOnLoad(host);
            host.AddComponent<UIDocument>().panelSettings = settings.PanelSettings;
            host.AddComponent<DevConsoleView>().Build(settings);
            host.AddComponent<FpsCounterView>().Build(settings);
        }

        private void OnDestroy()
        {
            DevConsole.OpenChanged -= OnOpenChanged;
            DevConsole.ClearRequested -= OnClearRequested;
            _toggle?.Dispose();
        }

        private void Build(DevConsoleSettingsSO settings)
        {
            _settings = settings;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(settings.StyleSheet);

            _window = new VisualElement();
            _window.AddToClassList("dev-console");
            _log = new ScrollView();
            _log.AddToClassList("dev-console__log");
            _input = new TextField();
            _input.AddToClassList("dev-console__input");
            _input.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _input.RegisterValueChangedCallback(OnInputChanged);
            _window.Add(_log);
            _window.Add(_input);
            _window.style.display = DisplayStyle.None;
            root.Add(_window);

            DevConsole.OpenChanged += OnOpenChanged;
            DevConsole.ClearRequested += OnClearRequested;
            _toggle = new InputAction("ToggleConsole", InputActionType.Button, settings.ToggleBinding);
            _toggle.performed += _ => DevConsole.SetOpen(!DevConsole.IsOpen);
            _toggle.Enable();

            Print("Developer console. Type Help for a list of commands.", LineClass);
        }

        private void OnOpenChanged(bool open)
        {
            _window.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open)
            {
                _input.SetValueWithoutNotify(string.Empty);
                FocusInput();
                ScrollToEnd();
            }
            else
            {
                _input.Blur();
            }
        }

        private void OnClearRequested() => _log.Clear();

        private void OnKeyDown(KeyDownEvent e)
        {
            // Tab arrives twice, as a key and as a character; neither may move the focus or reach the text.
            if (e.keyCode == KeyCode.Tab || e.character == '\t')
            {
                if (e.keyCode == KeyCode.Tab)
                {
                    CompleteInput();
                }
                Consume(e);
                return;
            }

            switch (e.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    Submit();
                    break;
                case KeyCode.UpArrow:
                    ShowHistory(_historyIndex - 1);
                    break;
                case KeyCode.DownArrow:
                    ShowHistory(_historyIndex + 1);
                    break;
                case KeyCode.Escape:
                    DevConsole.SetOpen(false);
                    break;
                default:
                    return;
            }
            e.StopPropagation();
        }

        /// Up, Down and Tab mean history and completion here, not moving between controls.
        private void OnNavigationMove(NavigationMoveEvent e) => Consume(e);

        private void Consume(EventBase e)
        {
            e.StopPropagation();
            _input.focusController?.IgnoreEvent(e);
        }

        private void CompleteInput()
        {
            Completion completion = DevConsole.Registry.Complete(_input.value);
            SetInput(completion.Line);
            if (completion.Matches.Count == 0) return;

            var usages = new StringBuilder();
            foreach (ConsoleCommand command in completion.Matches)
            {
                if (usages.Length > 0)
                {
                    usages.Append('\n');
                }
                usages.Append("  ").Append(command.Usage);
            }
            Print(usages.ToString(), LineClass);
        }

        /// Replaces the input line, leaving the cursor at its end.
        private void SetInput(string line)
        {
            _input.SetValueWithoutNotify(line);
            _input.SelectRange(line.Length, line.Length);
        }

        /// The toggle key also types its character into the focused field.
        private void OnInputChanged(ChangeEvent<string> e)
        {
            if (e.newValue.IndexOf(ToggleCharacter) >= 0)
            {
                _input.SetValueWithoutNotify(e.newValue.Replace(ToggleCharacter.ToString(), string.Empty));
            }
        }

        private void Submit()
        {
            string line = _input.value.Trim();
            _input.SetValueWithoutNotify(string.Empty);
            FocusInput();
            if (line.Length == 0) return;

            _history.Add(line);
            if (_history.Count > _settings.HistoryLength)
            {
                _history.RemoveAt(0);
            }
            _historyIndex = _history.Count;

            Print("> " + line, InputLineClass);
            CommandResult result = DevConsole.Execute(line);
            if (result.Message.Length > 0)
            {
                Print(result.Message, result.Succeeded ? LineClass : ErrorLineClass);
            }
        }

        private void ShowHistory(int index)
        {
            _historyIndex = Mathf.Clamp(index, 0, _history.Count);
            SetInput(_historyIndex < _history.Count ? _history[_historyIndex] : string.Empty);
        }

        private void Print(string text, string className)
        {
            var label = new Label(text) { enableRichText = false };
            label.AddToClassList(className);
            _log.Add(label);
            while (_log.childCount > _settings.MaxLogLines)
            {
                _log.RemoveAt(0);
            }
            ScrollToEnd();
        }

        // Both wait for the next layout: a window that has just appeared can't take focus or scroll yet.
        private void FocusInput() => _input.schedule.Execute(() => _input.Focus());

        private void ScrollToEnd() => _log.schedule.Execute(() => _log.scrollOffset = new Vector2(0f, float.MaxValue));
    }
}
