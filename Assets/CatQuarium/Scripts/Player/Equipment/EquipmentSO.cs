using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Player.Equipment
{
    /// A tool a player can keep in their hotbar.
    [CreateAssetMenu(menuName = "Cat-Quarium/Equipment", fileName = "Equipment")]
    public class EquipmentSO : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("Shown beside it in menus. Optional.")]
        [SerializeField] private Sprite icon;
        [Tooltip("The item lying in the world.")]
        [SerializeField] private NetworkObject worldPrefab;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public NetworkObject WorldPrefab => worldPrefab;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                Debug.LogError($"{name}: equipment needs a display name.", this);
            }
        }
    }
}
