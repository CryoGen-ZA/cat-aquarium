using CatQuarium.Player.Interaction;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;

namespace CatQuarium.Shop.Computer
{
    /// The backroom computer. One player uses it at a time; the host decides who.
    public class ComputerTerminal : NetworkBehaviour, IInteractable
    {
        [SerializeField] private ComputerDesktop desktop;

        private readonly SyncVar<NetworkObject> _user = new SyncVar<NetworkObject>();

        private ComputerPanel _panel;
        // Host only.
        private NetworkConnection _connection;

        public ComputerDesktop Desktop => desktop;

        private void Awake()
        {
            _user.OnChange += (previous, next, asServer) => ShowUser();
        }

        public override void OnStartServer()
        {
            ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
        }

        public override void OnStopServer()
        {
            ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
        }

        public override void OnStartClient()
        {
            ShowUser();
        }

        public override void OnStopClient()
        {
            Leave();
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (!who.Hands.IsFree) return null;

            return _user.Value == null ? "{Interact}: use computer" : "The computer is in use";
        }

        public void Interact(PlayerInteractor who)
        {
            if (_user.Value == null)
            {
                ServerUse(who.Player.GetComponent<NetworkObject>());
            }
        }

        /// Gives up the computer, if this player is using it.
        [ServerRpc(RequireOwnership = false)]
        public void RequestRelease(NetworkConnection sender = null)
        {
            if (sender == _connection)
            {
                Free();
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void ServerUse(NetworkObject player, NetworkConnection sender = null)
        {
            if (_user.Value != null || player == null || player.Owner != sender) return;

            _connection = sender;
            _user.Value = player;
        }

        private void Free()
        {
            _connection = null;
            _user.Value = null;
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped && connection == _connection)
            {
                Free();
            }
        }

        // Reads the current value: a host is told of a change twice, the second time with stale arguments.
        private void ShowUser()
        {
            NetworkObject user = _user.Value;
            if (user != null && user.IsOwner)
            {
                if (_panel != null) return;

                ComputerPanel panel = user.GetComponentInChildren<ComputerPanel>(true);
                if (panel.TryUse(this))
                {
                    _panel = panel;
                }
                else
                {
                    RequestRelease();
                }

                return;
            }

            Leave();
            desktop.ShowIdle(user != null);
        }

        private void Leave()
        {
            if (_panel == null) return;

            ComputerPanel panel = _panel;
            _panel = null;
            panel.Leave();
        }

        /// Called by the panel when its player walks away from the computer.
        internal void Left()
        {
            if (_panel == null) return;

            _panel = null;
            if (IsSpawned)
            {
                RequestRelease();
            }
        }
    }
}
