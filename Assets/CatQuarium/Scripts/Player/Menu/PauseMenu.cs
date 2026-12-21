using CatQuarium.Core.Net;
using CatQuarium.Core.Online;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Player.Menu
{
    /// <summary>
    /// Opened with Escape or Start: continue, invite friends, settings, or quit to the title screen. The world stops
    /// while it is open only for a host playing alone, as anyone else connected keeps playing.
    /// </summary>
    public class PauseMenu : PlayerMenu
    {
        private const string HiddenClass = "hidden";

        [SerializeField] private InputActionReference pause;

        private NetworkManager _network;
        private VisualElement _sheet;
        private VisualElement _actions;
        private VisualElement _confirm;
        private Label _title;
        private Label _code;
        private Button _continue;
        private Button _invite;
        private Button _settings;
        private Button _quit;
        private Button _quitConfirm;
        private Button _quitCancel;
        private bool _inSettings;
        private bool _confirming;
        private bool _frozen;
        private float _scale = 1f;
        // Escape is also Back, so a press handled by one of them is ignored by the other.
        private int _changedFrame = -1;

        protected override string PanelName => "pausePanel";

        /// Whether the world stops: only while open for a host whose own connection is the only one.
        public static bool ShouldFreeze(bool open, bool hosting, int connections)
        {
            return open && hosting && connections <= 1;
        }

        private void OnEnable()
        {
            _network = InstanceFinder.NetworkManager;
            VisualElement panel = Panel;
            _sheet = panel.Q("pauseSheet");
            _actions = panel.Q("pauseActions");
            _confirm = panel.Q("pauseConfirm");
            _title = panel.Q<Label>("pauseTitle");
            _code = panel.Q<Label>("pauseCode");
            _continue = panel.Q<Button>("pauseContinue");
            _invite = panel.Q<Button>("pauseInvite");
            _settings = panel.Q<Button>("pauseSettings");
            _quit = panel.Q<Button>("pauseQuit");
            _quitConfirm = panel.Q<Button>("pauseQuitConfirm");
            _quitCancel = panel.Q<Button>("pauseQuitCancel");

            _continue.clicked += Close;
            _invite.clicked += Invite;
            _settings.clicked += OpenSettings;
            _quit.clicked += Quit;
            _quitConfirm.clicked += Leave;
            _quitCancel.clicked += CancelQuit;
            pause.action.Enable();
            pause.action.performed += OnPause;
            if (_network != null)
            {
                _network.ServerManager.OnRemoteConnectionState += OnRemoteState;
            }

            Hide();
        }

        private void OnDisable()
        {
            _continue.clicked -= Close;
            _invite.clicked -= Invite;
            _settings.clicked -= OpenSettings;
            _quit.clicked -= Quit;
            _quitConfirm.clicked -= Leave;
            _quitCancel.clicked -= CancelQuit;
            pause.action.performed -= OnPause;
            if (_network != null && _network.ServerManager != null)
            {
                _network.ServerManager.OnRemoteConnectionState -= OnRemoteState;
            }

            Unfreeze();
        }

        public override void OnBack()
        {
            if (_inSettings || Time.frameCount == _changedFrame) return;

            if (_confirming)
            {
                CancelQuit();
                return;
            }

            Close();
        }

        protected override void OnClosed()
        {
            ShowConfirm(false);
            Unfreeze();
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            if (_inSettings || Time.frameCount == _changedFrame) return;

            if (IsOpen)
            {
                if (_confirming)
                {
                    CancelQuit();
                }
                else
                {
                    Close();
                }

                return;
            }

            // The press closed another screen.
            if (Player.MenuChangedThisFrame || !TryOpen()) return;

            _changedFrame = Time.frameCount;
            string code = CoopLobby.Code;
            _code.EnableInClassList(HiddenClass, code == null);
            _code.text = code == null ? string.Empty : $"Join code: {code}";
            _invite.EnableInClassList(HiddenClass, code == null || !SteamPlatform.IsRunning);
            ShowConfirm(false);
            UpdateFreeze(_network != null ? _network.ServerManager.Clients.Count : 0);
            Focus(_continue);
        }

        // Friends joining a host who paused alone start the world again, and it stops once the last one leaves.
        private void OnRemoteState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (!IsOpen) return;

            // Raised before a leaving connection is taken off the list.
            bool leaving = args.ConnectionState == RemoteConnectionState.Stopped;
            UpdateFreeze(_network.ServerManager.Clients.Count - (leaving ? 1 : 0));
        }

        private void UpdateFreeze(int connections)
        {
            bool hosting = _network != null && _network.IsServerStarted;
            bool freeze = ShouldFreeze(IsOpen, hosting, connections);
            _title.text = freeze ? "Paused" : "Menu";
            if (freeze == _frozen) return;

            if (freeze)
            {
                // Kept so that a speed set from the developer console comes back.
                _scale = Time.timeScale;
                Time.timeScale = 0f;
                _frozen = true;
            }
            else
            {
                Unfreeze();
            }
        }

        private void Unfreeze()
        {
            if (!_frozen) return;

            _frozen = false;
            Time.timeScale = _scale;
        }

        private void Invite()
        {
            if (CoopLobby.Code != null)
            {
                SteamPlatform.OpenInviteOverlay(CoopLobby.Code);
            }
        }

        // The title screen's page, which already applies and saves the video settings.
        private void OpenSettings()
        {
            ConnectionMenu menu = FindAnyObjectByType<ConnectionMenu>();
            if (menu == null) return;

            _inSettings = true;
            _sheet.AddToClassList(HiddenClass);
            menu.OpenSettingsInGame(OnSettingsClosed);
        }

        private void OnSettingsClosed()
        {
            _inSettings = false;
            _changedFrame = Time.frameCount;
            if (!IsOpen) return;

            _sheet.RemoveFromClassList(HiddenClass);
            Focus(_settings);
        }

        private void Quit()
        {
            if (_network != null && _network.IsServerStarted && _network.ServerManager.Clients.Count > 1)
            {
                ShowConfirm(true);
                Focus(_quitCancel);
                return;
            }

            Leave();
        }

        private void CancelQuit()
        {
            _changedFrame = Time.frameCount;
            ShowConfirm(false);
            Focus(_quit);
        }

        private void Leave()
        {
            Close();
            ConnectionMenu menu = FindAnyObjectByType<ConnectionMenu>();
            if (menu != null)
            {
                menu.LeaveGame();
            }
            else if (_network != null)
            {
                _network.ClientManager.StopConnection();
            }
        }

        private void ShowConfirm(bool show)
        {
            _confirming = show;
            _actions.EnableInClassList(HiddenClass, show);
            _confirm.EnableInClassList(HiddenClass, !show);
        }

        // After layout, as a button that has just been shown cannot take focus yet.
        private static void Focus(Button button)
        {
            button.schedule.Execute(button.Focus);
        }
    }
}
