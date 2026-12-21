using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Player.Equipment
{
    /// One position on a rack, aimed at to put an item back on it or to call its item back.
    public class RackSlot : MonoBehaviour, IInteractable
    {
        private const string HeldPrompt = "In a player's hotbar";

        [SerializeField] private EquipmentRack rack;
        [SerializeField] private int index;

        private string _recallPrompt;
        private string _hangPrompt;
        private PlayerInteractor _lookedAtBy;
        private PlayerHotbar _hotbar;

        private void Awake()
        {
            _recallPrompt = $"{{Interact}}: recall {rack.ItemAt(index).DisplayName}";
            _hangPrompt = $"{{Interact}}: put back {rack.ItemAt(index).DisplayName}";
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (!who.Hands.IsFree) return null;

            Remember(who);
            if (rack.CanHang(index, _hotbar.Equipped)) return _hangPrompt;

            switch (rack.GetState(index))
            {
                case RackItemState.Away: return _recallPrompt;
                case RackItemState.Held: return HeldPrompt;
                default: return null;
            }
        }

        public void Interact(PlayerInteractor who)
        {
            Remember(who);
            if (rack.CanHang(index, _hotbar.Equipped))
            {
                _hotbar.RequestHang(index);
            }
            else if (rack.GetState(index) == RackItemState.Away)
            {
                _hotbar.RequestRecall(index);
            }
        }

        // The prompt is read every frame, so the lookup is kept.
        private void Remember(PlayerInteractor who)
        {
            if (who == _lookedAtBy) return;

            _lookedAtBy = who;
            _hotbar = who.Player.GetComponent<PlayerHotbar>();
        }
    }
}
