using UnityEngine;

namespace CatQuarium.Core.Net
{
    /// Connection settings for co-op play.
    [CreateAssetMenu(menuName = "Cat-Quarium/Co-op", fileName = "Coop")]
    public class CoopSO : ScriptableObject
    {
        [SerializeField] private int port = 7770;
        [SerializeField] private string defaultAddress = "localhost";

        public ushort Port => (ushort)port;
        public string DefaultAddress => defaultAddress;

        private void OnValidate()
        {
            if (port < 1 || port > ushort.MaxValue || string.IsNullOrWhiteSpace(defaultAddress))
            {
                Debug.LogError($"{name}: needs a valid port and a default address.", this);
            }
        }
    }
}
