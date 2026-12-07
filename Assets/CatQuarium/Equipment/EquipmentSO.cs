using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Equipment
{
    /// A tool a player can keep in their hotbar.
    [CreateAssetMenu(menuName = "Cat-Quarium/Equipment", fileName = "Equipment")]
    public class EquipmentSO : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("The item lying in the world. Assigned by the scene builder.")]
        [SerializeField] private NetworkObject worldPrefab;

        public string DisplayName => displayName;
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
