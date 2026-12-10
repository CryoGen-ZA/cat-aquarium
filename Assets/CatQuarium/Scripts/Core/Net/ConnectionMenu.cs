using CatQuarium.Core.Save;
using FishNet;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace CatQuarium.Core.Net
{
    /// Host and join screen, shown whenever this machine is not in a game.
    public class ConnectionMenu : MonoBehaviour
    {
        [SerializeField] private CoopSO config;
        [SerializeField] private UIDocument document;
        [SerializeField] private GameObject menuCamera;

        private VisualElement _panel;
        private TextField _address;
        private GameSave _save;
        private SaveSlotRows _slots;
        private VisualElement _slotList;
        private Button _joinButton;
        private Label _status;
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
            _network.ClientManager.OnClientConnectionState += OnClientState;
            VisualElement root = document.rootVisualElement;
            _panel = root.Q("connectionPanel");
            _address = root.Q<TextField>("address");
            _slotList = root.Q("saveSlots");
            _joinButton = root.Q<Button>("joinButton");
            _status = root.Q<Label>("status");
            _address.value = config.DefaultAddress;
            _save = _network.GetComponent<GameSave>();
            _slots = new SaveSlotRows(root, _save.Store, Host);
            _joinButton.clicked += Join;
            ShowMenu(true);
        }

        private void OnDestroy()
        {
            if (_network != null)
            {
                _network.ClientManager.OnClientConnectionState -= OnClientState;
            }
        }

        /// Starts a server on this machine with a save slot, and joins it.
        public void Host(int slot, bool newGame)
        {
            if (!_save.TryChoose(slot, newGame))
            {
                _status.text = "That save cannot be read.";
                return;
            }

            _network.TransportManager.Transport.SetPort(config.Port);
            if (!_network.ServerManager.StartConnection())
            {
                _save.Cancel();
                _status.text = $"Could not host. Is port {config.Port} already in use?";
                return;
            }

            _network.ClientManager.StartConnection("localhost");
        }

        /// Joins the host at the address typed in the menu.
        public void Join()
        {
            _network.TransportManager.Transport.SetPort(config.Port);
            _network.ClientManager.StartConnection(_address.value.Trim());
        }

        private void OnClientState(ClientConnectionStateArgs args)
        {
            switch (args.ConnectionState)
            {
                case LocalConnectionState.Starting:
                    SetButtons(false);
                    _status.text = "Connecting...";
                    break;
                case LocalConnectionState.Stopping:
                    // A host leaving saves now, while its player still holds what it held and the world is whole:
                    // FishNet removes the world before it says the server is stopping.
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
                    _status.text = _connected ? "Disconnected." : "Could not connect.";
                    _connected = false;
                    // A host without its own player has no way to stop the server later.
                    if (_network.ServerManager.Started)
                    {
                        _network.ServerManager.StopConnection(true);
                    }

                    ShowMenu(true);
                    break;
            }
        }

        private void ShowMenu(bool show)
        {
            // The scene may be unloading when the connection closes.
            if (menuCamera == null) return;

            _panel.EnableInClassList("hidden", !show);
            menuCamera.SetActive(show);
            SetButtons(show);
            if (show)
            {
                _slots.Refresh();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void SetButtons(bool interactable)
        {
            _slotList.SetEnabled(interactable);
            _joinButton.SetEnabled(interactable);
        }
    }
}
