using System.Collections.Generic;
using CatQuarium.Player.Interaction;
using FishNet;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Player.Equipment
{
    /// A piece of equipment lying in the world, on a rack or off it.
    public partial class EquipmentPickup : NetworkBehaviour, IInteractable
    {
        private const string FullPrompt = "Hotbar full";

        // Kept so a rack can find its own item without searching the scene.
        [AutoStaticsCleanup]
        private static readonly List<EquipmentPickup> InWorld = new List<EquipmentPickup>();

        [SerializeField] private EquipmentSO item;

        private readonly SyncVar<int> _home = new SyncVar<int>(HotbarSlots.NoHome);

        private PlayerInteractor _lookedAtBy;
        private PlayerHotbar _hotbar;
        private string _prompt;

        public EquipmentSO Item => item;
        /// The rack position this item belongs to, or <see cref="HotbarSlots.NoHome"/>.
        public int Home => _home.Value;

        public override void OnStartNetwork()
        {
            InWorld.Add(this);
        }

        public override void OnStopNetwork()
        {
            InWorld.Remove(this);
        }

        /// Puts an item into the world. Host only.
        public static void Spawn(EquipmentSO item, int home, Vector3 position, Quaternion rotation)
        {
            NetworkObject spawned = Instantiate(item.WorldPrefab, position, rotation);
            InstanceFinder.ServerManager.Spawn(spawned);
            spawned.GetComponent<EquipmentPickup>()._home.Value = home;
        }

        /// Moves this item to another rack position. Host only.
        [Server]
        public void SetHome(int home)
        {
            _home.Value = home;
        }

        /// Whether anything lies within <paramref name="tolerance"/> of a point.
        public static bool IsAnyAt(Vector3 position, float tolerance)
        {
            foreach (EquipmentPickup pickup in InWorld)
            {
                if (pickup.IsSpawned && (pickup.transform.position - position).sqrMagnitude < tolerance * tolerance)
                {
                    return true;
                }
            }

            return false;
        }

        /// Finds the item belonging to a rack position, unless it is in someone's hotbar.
        public static bool TryFind(int home, out EquipmentPickup found)
        {
            foreach (EquipmentPickup pickup in InWorld)
            {
                if (pickup.Home != home || !pickup.IsSpawned) continue;

                found = pickup;
                return true;
            }

            found = null;
            return false;
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (!who.Hands.IsFree) return null;

            Remember(who);
            return _hotbar.IsFull ? FullPrompt : _prompt;
        }

        public void Interact(PlayerInteractor who)
        {
            Remember(who);
            if (!_hotbar.IsFull)
            {
                _hotbar.RequestPickUp(this);
            }
        }

        // The prompt is read every frame, so the lookup is kept.
        private void Remember(PlayerInteractor who)
        {
            if (who == _lookedAtBy) return;

            _lookedAtBy = who;
            _hotbar = who.Player.GetComponent<PlayerHotbar>();
            _prompt = $"{{Interact}}: pick up {item.DisplayName}";
        }
    }
}
