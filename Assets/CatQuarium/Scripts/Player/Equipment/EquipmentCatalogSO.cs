using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Player.Equipment
{
    /// All equipment, referred to over the network by position, and the size of the hotbar.
    [CreateAssetMenu(menuName = "Cat-Quarium/Equipment Catalog", fileName = "EquipmentCatalog")]
    public class EquipmentCatalogSO : ScriptableObject
    {
        [SerializeField] private EquipmentSO[] items = Array.Empty<EquipmentSO>();
        [Tooltip("Hotbar slots, including the first, which is always empty paws.")]
        [SerializeField, Range(2, 9)] private int slotCount = 5;

        public IReadOnlyList<EquipmentSO> Items => items;
        public int SlotCount => slotCount;

        public int IndexOf(EquipmentSO item)
        {
            return Array.IndexOf(items, item);
        }

        private void OnValidate()
        {
            if (items.Length == 0 || Array.IndexOf(items, null) >= 0 || slotCount < 2 || slotCount > 9)
            {
                Debug.LogError($"{name}: needs 2 to 9 slots and a list of equipment with no empty entries.", this);
            }
        }
    }
}
