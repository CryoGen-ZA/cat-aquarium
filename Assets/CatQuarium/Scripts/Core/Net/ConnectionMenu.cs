using System;
using CatQuarium.Core.Online;
using CatQuarium.Core.Save;
using CatQuarium.Core.UI;
using FishNet;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace CatQuarium.Core.Net
{
    /// Title screen and session selection, shown while this machine is out of game.
    public class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private CoopSO config;
        [SerializeField] private UIDocument document;
        [SerializeField] private GameObject menuCamera;

        private VisualElement _panel;
        private VisualElement _main;
        private VisualElement _play;
        private VisualElement _saves;
        private VisualElement _settings;
        private VisualElement _join;
        private VisualElement _current;
        private TextField _code;
        private Label _status;
        private GameSave _save;
        private SaveSlotRows _slots;
        private VideoRuntime _video;
        private VideoSettingsPanel _options;
        private NetworkManager _network;
        private CoopTransport _transport;
        private bool _connected;
        private bool _leaving;
        private bool _lostOnline;
        private bool _inGame;
        private Action _settingsClosed;

        private void Awake()
        {
            // A player whose window loses focus must keep sending and, if hosting, simulating.
            Application.runInBackground = true;
            SteamPlatform.Initialise(config.SteamAppId);
        }

        private void Start()
        {
            _network = InstanceFinder.NetworkManager;
            _save = _network.GetComponent<GameSave>();
            _panel = document.rootVisualElement.Q("connectionPanel");
            _main = _panel.Q("mainPage");
            _play = _panel.Q("playPage");
            _saves = _panel.Q("savePage");
            _settings = _panel.Q("settingsPage");
            _join = _panel.Q("joinPage");
            _code = _join.Q<TextField>("joinCode");
            _transport = new CoopTransport(_network, config);
            _status = _panel.Q<Label>("status");
            _video = new VideoRuntime(_network, menuCamera.GetComponent<Camera>());
            _options = new VideoSettingsPanel(_settings, _video, CloseSettings);
            _slots = new SaveSlotRows(_saves, _save.Store, Host);

            _main.Q<Button>("playButton").clicked += () => Show(_play, "startButton");
            _main.Q<Button>("customiseButton").SetEnabled(false);
            _main.Q<Button>("settingsButton").clicked += () =>
            {
                _options.Open(false);
                Show(_settings, "resolution");
            };
            _main.Q<Button>("quitButton").clicked += Quit;
            _play.Q<Button>("startButton").clicked += () =>
            {
                _slots.Refresh();
                // Not Back, from which a gamepad cannot move up to every slot.
                Show(_saves, _slots.First()?.name ?? "saveBack");
            };
            _play.Q<Button>("joinButton").clicked += Join;
            _play.Q<Button>("playBack").clicked += Back;
            _saves.Q<Button>("saveBack").clicked += Back;
            _settings.Q<Button>("settingsBack").clicked += Back;
            _join.Q<Button>("joinConfirm").clicked += JoinTyped;
            _join.Q<Button>("joinFriends").clicked += () => Application.OpenURL("steam://open/friends");
            _join.Q<Button>("joinBack").clicked += Back;
            _code.RegisterCallback<NavigationSubmitEvent>(_ => JoinTyped());
            _panel.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                Back();
                evt.StopPropagation();
            });
            // Above the HUD, which shares its panel settings, so that Settings opened in game takes the pointer.
            document.sortingOrder = 1;
            _network.ClientManager.OnClientConnectionState += OnClientState;
            SteamPlatform.JoinRequested += JoinCoded;
            CoopLobby.Lost += OnLobbyLost;
            EosLogin.SignedOut += OnSignedOut;
            ShowMenu(true);
            if (SteamPlatform.TryTakeLaunchJoin(out string code))
            {
                JoinCoded(code);
            }
        }

        private void OnDestroy()
        {
            if (_network != null && _network.ClientManager != null)
            {
                _network.ClientManager.OnClientConnectionState -= OnClientState;
            }

            SteamPlatform.JoinRequested -= JoinCoded;
            CoopLobby.Lost -= OnLobbyLost;
            EosLogin.SignedOut -= OnSignedOut;
            _transport?.Dispose();
            _video?.Dispose();
        }

        /// Starts a server on this machine with a save slot, and joins it. Online, opens a lobby for friends first.
        public void Host(int slot, bool newGame)
        {
            if (!_transport.UsesEos)
            {
                if (!_save.TryChoose(slot, newGame))
                {
                    Status("That save cannot be read.");
                    return;
                }

                StartHost();
                return;
            }

            Busy("Signing in...");
            EosLogin.Login(config.LoginMode, (signedIn, error) =>
            {
                if (!signedIn)
                {
                    Fail(error);
                    return;
                }

                if (!_save.TryChoose(slot, newGame, EosLogin.LocalUserId.ToString()))
                {
                    Fail("That save cannot be read.");
                    return;
                }

                Status("Opening the game...");
                CoopLobby.Host((uint)config.MaxPlayers, config.LobbyPermission, config.LobbyBucket, (opened, why) =>
                {
                    if (!opened)
                    {
                        _save.Cancel();
                        Fail(why);
                        return;
                    }

                    StartHost();
                });
            });
        }

        /// Asks for a friend's join code online, or connects to the local test host in the Editor.
        public void Join()
        {
            if (_transport.UsesEos)
            {
                _code.value = string.Empty;
                Show(_join, "joinCode");
                return;
            }

            if (!_transport.StartClient(null))
            {
                _panel.SetEnabled(true);
                Status("Could not connect to the local server.");
            }
        }

        /// Shows the settings page over the game. Calls closed once the player applies or backs out.
        public void OpenSettingsInGame(Action closed)
        {
            _inGame = true;
            _settingsClosed = closed;
            // Connecting disabled the panel, and it stays so while in game.
            _panel.SetEnabled(true);
            _panel.RemoveFromClassList("hidden");
            _options.Open(true);
            Show(_settings, "resolution");
        }

        /// Ends this player's game and returns to the title screen. A host saves and closes the game for everyone.
        public void LeaveGame()
        {
            if (!_network.ClientManager.Started) return;

            _leaving = true;
            _network.ClientManager.StopConnection();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Back()
        {
            if (!_panel.enabledSelf || _current == _main) return;
            if (_current == _settings)
            {
                _options.Cancel();
                CloseSettings();
            }
            else if (_current == _saves)
            {
                Show(_play, "startButton");
            }
            else if (_current == _join)
            {
                Show(_play, "joinButton");
            }
            else
            {
                Show(_main, "playButton");
            }
        }

        private void CloseSettings()
        {
            if (!_inGame)
            {
                Show(_main, "settingsButton");
                return;
            }

            _inGame = false;
            _panel.AddToClassList("hidden");
            Action closed = _settingsClosed;
            _settingsClosed = null;
            closed?.Invoke();
        }

        private void Show(VisualElement page, string focus)
        {
            Status(string.Empty);
            _current?.AddToClassList("hidden");
            _current = page;
            page.RemoveFromClassList("hidden");
            if (page == _main)
            {
                _options.ShowTitleView();
            }

            page.schedule.Execute(() => page.Q(focus).Focus());
        }

        private void StartHost()
        {
            if (_transport.StartHost(out string error)) return;

            _save.Cancel();
            CoopLobby.Leave();
            Fail(error);
        }

        private void JoinTyped()
        {
            if (JoinCode.TryNormalise(_code.value, out string code))
            {
                JoinCoded(code);
            }
            else
            {
                Status($"A code is {JoinCode.Length} letters and numbers.");
            }
        }

        // From the join page, a Steam invite or the launch options. Ignored while busy or already in a game.
        private void JoinCoded(string code)
        {
            if (!_transport.UsesEos || !_panel.enabledSelf || _network.ClientManager.Started
                || _network.ServerManager.Started)
            {
                return;
            }

            Busy("Signing in...");
            EosLogin.Login(config.LoginMode, (signedIn, error) =>
            {
                if (!signedIn)
                {
                    Fail(error);
                    return;
                }

                Status("Finding the game...");
                CoopLobby.Join(code, (host, why) =>
                {
                    if (host == null)
                    {
                        Fail(why);
                    }
                    else if (!_transport.StartClient(host))
                    {
                        CoopLobby.Leave();
                        Fail("Could not connect.");
                    }
                });
            });
        }

        // The host left or closed the lobby: their game is over for this player too.
        private void OnLobbyLost()
        {
            if (!_network.ServerManager.Started && _network.ClientManager.Started)
            {
                _network.ClientManager.StopConnection();
            }
        }

        // EOS could not renew this player's sign-in, so the lobby and connections are going. A host saves on the
        // way out.
        private void OnSignedOut()
        {
            if (!_transport.UsesEos || !_network.ClientManager.Started) return;

            _lostOnline = true;
            _network.ClientManager.StopConnection();
        }

        private void Busy(string message)
        {
            _panel.SetEnabled(false);
            Status(message);
        }

        private void Fail(string message)
        {
            _panel.SetEnabled(true);
            Status(message);
        }

        private void Status(string message)
        {
            _status.text = message;
            _status.EnableInClassList("hidden", string.IsNullOrEmpty(message));
        }

        private void OnClientState(ClientConnectionStateArgs args)
        {
            switch (args.ConnectionState)
            {
                case LocalConnectionState.Starting:
                    _panel.SetEnabled(false);
                    Status("Connecting...");
                    break;
                case LocalConnectionState.Stopping:
                    // Save before FishNet removes the host's player and their fish.
                    if (_network.ServerManager.Started)
                    {
                        _save.Save();
                    }

                    break;
                case LocalConnectionState.Started:
                    _connected = true;
                    ShowMenu(false);
                    break;
                case LocalConnectionState.Stopped:
                    if (_network.ServerManager.Started)
                    {
                        _network.ServerManager.StopConnection(true);
                    }

                    CoopLobby.Leave();

                    ShowMenu(true);
                    Status(_lostOnline ? "Lost the connection to online play."
                        : _leaving ? string.Empty
                        : _connected ? "Disconnected." : "Could not connect.");
                    _connected = false;
                    _leaving = false;
                    _lostOnline = false;
                    break;
            }
        }

        private void ShowMenu(bool show)
        {
            if (menuCamera == null) return;

            _panel.EnableInClassList("hidden", !show);
            menuCamera.SetActive(show);
            if (show)
            {
                // The game ended under Settings opened from it, and the pause menu has gone with the player.
                if (_inGame)
                {
                    _options.Cancel();
                    _inGame = false;
                    _settingsClosed = null;
                }

                _panel.SetEnabled(true);
                Show(_main, "playButton");
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }
}
