using UnityEngine;

namespace CatQuarium.Net
{
    /// Connection settings for co-op play.
    [CreateAssetMenu(menuName = "Cat-Quarium/Co-op", fileName = "Coop")]
    public class CoopSO : ScriptableObject
    {
        [Tooltip("Including the host. Rebuild the scene after changing.")]
        [SerializeField] private int maxPlayers = 4;
        [SerializeField] private int port = 7770;
        [SerializeField] private string defaultAddress = "localhost";

        public int MaxPlayers => maxPlayers;
        public ushort Port => (ushort)port;
        public string DefaultAddress => defaultAddress;

        private void OnValidate()
        {
            if (maxPlayers < 1 || port < 1 || port > ushort.MaxValue || string.IsNullOrWhiteSpace(defaultAddress))
            {
                Debug.LogError($"{name}: needs at least one player, a valid port and a default address.", this);
            }
        }
    }
}
