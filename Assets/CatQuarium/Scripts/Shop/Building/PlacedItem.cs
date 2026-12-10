using System.Collections.Generic;
using FishNet.Object;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// Lets a placed object say which item of the build menu it is.
    public class PlacedItem : MonoBehaviour
    {
        [SerializeField] private PlaceableSO item;

        // Empties itself, as every entry leaves when disabled.
        [NoAutoStaticsCleanup]
        private static readonly List<PlacedItem> Enabled = new List<PlacedItem>();

        private NetworkObject _network;

        /// Every enabled one, including any that are not in the game: check <see cref="IsInGame"/>.
        public static IReadOnlyList<PlacedItem> All => Enabled;

        public PlaceableSO Item => item;

        /// False for one being previewed or on its way out.
        public bool IsInGame => _network != null && _network.IsSpawned;

        private void Awake()
        {
            _network = GetComponent<NetworkObject>();
        }

        private void OnEnable()
        {
            Enabled.Add(this);
        }

        private void OnDisable()
        {
            Enabled.Remove(this);
        }
    }
}
