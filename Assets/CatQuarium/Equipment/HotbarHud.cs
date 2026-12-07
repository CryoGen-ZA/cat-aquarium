using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Equipment
{
    /// The row of hotbar slots on screen.
    public class HotbarHud : MonoBehaviour
    {
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private UIDocument document;

        private readonly List<Label> _slots = new List<Label>();
        private VisualElement _row;

        private void OnEnable()
        {
            _row = document.rootVisualElement.Q("hotbar");
            _row.Clear();
            _slots.Clear();
            hotbar.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            hotbar.Changed -= Refresh;
        }

        private void Refresh()
        {
            while (_slots.Count < hotbar.SlotCount)
            {
                Label slot = new Label();
                slot.AddToClassList("slot");
                _row.Add(slot);
                _slots.Add(slot);
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                EquipmentSO item = hotbar.GetItem(i);
                string name = i == HotbarSlots.PawsSlot ? "Paws" : item != null ? item.DisplayName : string.Empty;
                _slots[i].text = $"{i + 1}\n{name}";
                _slots[i].EnableInClassList("slot--selected", i == hotbar.Selected);
            }
        }
    }
}
