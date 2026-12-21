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
        private VisualElement _current;
        private Label _status;
        private GameSave _save;
        private SaveSlotRows _slots;
        private VideoRuntime _video;
        private VideoSettingsPanel _options;
        private NetworkManager _network;
        private bool _connected;

        private void Awake()
        {
            // A player whose window loses focus must keep sending and, if hosting, simulating.
            Application.runInBackground = true;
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
            _status = _panel.Q<Label>("status");
            _video = new VideoRuntime(_network, menuCamera.GetComponent<Camera>());
            _options = new VideoSettingsPanel(_settings, _video, () => Show(_main, "settingsButton"));
            _slots = new SaveSlotRows(_saves, _save.Store, Host);

            _main.Q<Button>("playButton").clicked += () => Show(_play, "startButton");
            _main.Q<Button>("customiseButton").SetEnabled(false);
            _main.Q<Button>("settingsButton").clicked += () =>
            {
                _options.Open();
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
            _panel.RegisterCallback<NavigationCancelEvent>(evt =>
            {
                Back();
                evt.StopPropagation();
            });
            _network.ClientManager.OnClientConnectionState += OnClientState;
            ShowMenu(true);
        }

        private void OnDestroy()
        {
            if (_network != null && _network.ClientManager != null)
            {
                _network.ClientManager.OnClientConnectionState -= OnClientState;
            }

            _video?.Dispose();
        }

        /// Starts a server on this machine with a save slot, and joins it.
        public void Host(int slot, bool newGame)
        {
            if (!_save.TryChoose(slot, newGame))
            {
                Status("That save cannot be read.");
                return;
            }

            _network.TransportManager.Transport.SetPort(config.Port);
            if (!_network.ServerManager.StartConnection())
            {
                _save.Cancel();
                Status($"Could not host. Is port {config.Port} already in use?");
                return;
            }

            if (!_network.ClientManager.StartConnection("localhost"))
            {
                _save.Cancel();
                _network.ServerManager.StopConnection(true);
                _panel.SetEnabled(true);
                Status("Could not connect to the local server.");
            }
        }

        /// Opens Steam Friends in a build, or connects to the local test host in the Editor.
        public void Join()
        {
#if UNITY_EDITOR
            if (!_network.ClientManager.StartConnection("127.0.0.1", config.Port))
            {
                _panel.SetEnabled(true);
                Status("Could not connect to the local server.");
            }
#else
            Application.OpenURL("steam://open/friends");
#endif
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
                Show(_main, "settingsButton");
            }
            else if (_current == _saves)
            {
                Show(_play, "startButton");
            }
            else
            {
                Show(_main, "playButton");
            }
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

                    ShowMenu(true);
                    Status(_connected ? "Disconnected." : "Could not connect.");
                    _connected = false;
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
                _panel.SetEnabled(true);
                Show(_main, "playButton");
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }
}
