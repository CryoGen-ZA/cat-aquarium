using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Player.Equipment
{
    /// One position on a rack, aimed at to call its item back.
    public class RackSlot : MonoBehaviour, IInteractable
    {
        private const string HeldPrompt = "In a player's hotbar";

        [SerializeField] private EquipmentRack rack;
        [SerializeField] private int index;

        private string _recallPrompt;

        private void Awake()
        {
            _recallPrompt = $"E: recall {rack.ItemAt(index).DisplayName}";
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (!who.Hands.IsFree) return null;

            switch (rack.GetState(index))
            {
                case RackItemState.Away: return _recallPrompt;
                case RackItemState.Held: return HeldPrompt;
                default: return null;
            }
        }

        public void Interact(PlayerInteractor who)
        {
            if (rack.GetState(index) == RackItemState.Away)
            {
                who.Player.GetComponent<PlayerHotbar>().RequestRecall(index);
            }
        }
    }
}
