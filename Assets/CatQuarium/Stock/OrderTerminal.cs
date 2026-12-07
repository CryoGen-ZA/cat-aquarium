using CatQuarium.Interaction;
using UnityEngine;

namespace CatQuarium.Stock
{
    /// The backroom computer.
    public class OrderTerminal : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteractor who)
        {
            return who.Hands.IsFree ? "E: use computer" : null;
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<OrderPanel>().Open();
        }
    }
}
