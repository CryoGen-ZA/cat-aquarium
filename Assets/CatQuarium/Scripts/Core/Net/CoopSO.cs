using Epic.OnlineServices.Lobby;
using UnityEngine;

namespace CatQuarium.Core.Net
{
    /// How a player signs in to EOS for online co-op.
    public enum EosLoginMode
    {
        /// Steam first, falling back to an EOS device id. Use while Steam is not yet set up in the EOS portal.
        SteamThenDevice,
        /// Steam only: the same EOS user on every machine the player uses.
        SteamOnly,
        /// An EOS device id only, one EOS user per machine.
        DeviceOnly
    }

    /// Connection settings for co-op play.
    [CreateAssetMenu(menuName = "Cat-Quarium/Co-op", fileName = "Coop")]
    public class CoopSO : ScriptableObject
    {
        /// Steam's shared test app, for development before the game has its own.
        public const uint SpacewarAppId = 480;

        [SerializeField] private int maxPlayers = 4;

        [Header("Local (Tugboat)")]
        [SerializeField] private int port = 7770;
        [SerializeField] private string defaultAddress = "localhost";

        [Header("Online (Steam and EOS)")]
        [SerializeField] private uint steamAppId = SpacewarAppId;
        [SerializeField] private EosLoginMode loginMode = EosLoginMode.SteamThenDevice;
        [Tooltip("Who may join a lobby by its code. JoinViaPresence keeps it out of lobby searches.")]
        [SerializeField] private LobbyPermissionLevel lobbyPermission = LobbyPermissionLevel.Joinviapresence;
        [Tooltip("Lobby bucket: lobbies are only ever looked up within it. Change it when versions stop being "
            + "able to play together.")]
        [SerializeField] private string lobbyBucket = "coop";
        [Tooltip("Play over EOS in the Editor too. Off, the Editor and Multiplayer Play Mode use Tugboat.")]
        [SerializeField] private bool useEosInEditor;

        /// Players in one game, the host included.
        public int MaxPlayers => maxPlayers;
        public ushort Port => (ushort)port;
        public string DefaultAddress => defaultAddress;
        public uint SteamAppId => steamAppId;
        public EosLoginMode LoginMode => loginMode;
        public LobbyPermissionLevel LobbyPermission => lobbyPermission;
        public string LobbyBucket => lobbyBucket;

        /// Whether co-op goes over EOS: always in a build, and in the Editor only when asked.
        public bool UsesEos
        {
            get
            {
#if UNITY_EDITOR
                return useEosInEditor;
#else
                return true;
#endif
            }
        }

        private void OnValidate()
        {
            if (port < 1 || port > ushort.MaxValue || string.IsNullOrWhiteSpace(defaultAddress))
            {
                Debug.LogError($"{name}: needs a valid port and a default address.", this);
            }

            if (maxPlayers < 1 || steamAppId == 0 || string.IsNullOrWhiteSpace(lobbyBucket))
            {
                Debug.LogError($"{name}: needs at least one player, a Steam app id and a lobby bucket.", this);
            }
        }
    }
}
