using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Player.Equipment
{
    /// The row of hotbar slots on screen.
    public class HotbarHud : MonoBehaviour
    {
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private UIDocument document;

        private readonly List<Label> _slots = new List<Label>();
        private readonly List<VisualElement> _icons = new List<VisualElement>();
        private VisualElement _row;

        private void OnEnable()
        {
            _row = document.rootVisualElement.Q("hotbar");
            _row.Clear();
            _slots.Clear();
            _icons.Clear();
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
                VisualElement icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("slot__icon");
                if (_slots.Count == HotbarSlots.PawsSlot)
                {
                    icon.AddToClassList("slot__icon--paws");
                }

                slot.Add(icon);
                _icons.Add(icon);
                _row.Add(slot);
                _slots.Add(slot);
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                EquipmentSO item = hotbar.GetItem(i);
                bool paws = i == HotbarSlots.PawsSlot;
                Sprite picture = item != null ? item.Icon : null;
                bool fallback = item != null && picture == null;
                _slots[i].text = fallback ? $"{i + 1}\n{item.DisplayName}" : (i + 1).ToString();
                _slots[i].EnableInClassList("slot--text", fallback);
                if (!paws)
                {
                    _icons[i].style.backgroundImage = new StyleBackground(picture);
                }

                _icons[i].EnableInClassList("hidden", !paws && picture == null);
                _slots[i].EnableInClassList("slot--selected", i == hotbar.Selected);
            }
        }
    }
}
