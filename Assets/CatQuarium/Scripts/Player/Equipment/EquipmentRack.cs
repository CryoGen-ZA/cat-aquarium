using FishNet;
using FishNet.Transporting;
using UnityEngine;

namespace CatQuarium.Player.Equipment
{
    /// Where a rack position's item is.
    public enum RackItemState
    {
        Home,
        Away,
        Held
    }

    /// Puts equipment out on its spots when the host starts, and brings strays back.
    public class EquipmentRack : MonoBehaviour
    {
        private const float HomeTolerance = 0.1f;

        [Tooltip("What belongs on each spot, in the same order.")]
        [SerializeField] private EquipmentSO[] items;
        [SerializeField] private Transform[] spots;

        public int SpotCount => spots.Length;

        private void Start()
        {
            InstanceFinder.ServerManager.OnServerConnectionState += OnServerState;
        }

        private void OnDestroy()
        {
            if (InstanceFinder.ServerManager != null)
            {
                InstanceFinder.ServerManager.OnServerConnectionState -= OnServerState;
            }
        }

        /// What belongs on a spot.
        public EquipmentSO ItemAt(int spot)
        {
            return items[spot];
        }

        public Vector3 GetSpot(int spot)
        {
            return spots[spot].position;
        }

        /// Whether a position's item is on it, lying elsewhere, or in a player's hotbar.
        public RackItemState GetState(int spot)
        {
            return GetState(spot, out _);
        }

        /// Brings a position's item back from wherever it lies. Host only; does nothing if it is held.
        public void Recall(int spot)
        {
            if (GetState(spot, out EquipmentPickup stray) != RackItemState.Away) return;

            InstanceFinder.ServerManager.Despawn(stray.NetworkObject);
            Put(spot);
        }

        /// Whether an item can be put back on a position: it is for that kind of item, and nothing rests on it.
        public bool CanHang(int spot, EquipmentSO item)
        {
            return items[spot] == item && !EquipmentPickup.IsAnyAt(spots[spot].position, HomeTolerance);
        }

        /// <summary>
        /// Puts an item taken out of a hotbar on a position that <see cref="CanHang"/> allows, which becomes its
        /// home. Whatever belonged there belongs to <paramref name="oldHome"/> from now on. Host only.
        /// </summary>
        public void Hang(int spot, int oldHome)
        {
            if (oldHome != spot)
            {
                Rehome(spot, oldHome);
            }

            Put(spot);
        }

        // The item is either lying somewhere or in one player's hotbar.
        private static void Rehome(int from, int to)
        {
            if (EquipmentPickup.TryFind(from, out EquipmentPickup lying))
            {
                lying.SetHome(to);
                return;
            }

            foreach (PlayerHotbar hotbar in FindObjectsByType<PlayerHotbar>())
            {
                hotbar.ReplaceHome(from, to);
            }
        }

        private RackItemState GetState(int spot, out EquipmentPickup found)
        {
            if (!EquipmentPickup.TryFind(spot, out found)) return RackItemState.Held;

            bool home = (found.transform.position - spots[spot].position).sqrMagnitude < HomeTolerance * HomeTolerance;
            return home ? RackItemState.Home : RackItemState.Away;
        }

        private void Put(int spot)
        {
            EquipmentPickup.Spawn(items[spot], spot, spots[spot].position, spots[spot].rotation);
        }

        private void OnServerState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Started) return;

            for (int i = 0; i < spots.Length; i++)
            {
                Put(i);
            }
        }
    }
}
