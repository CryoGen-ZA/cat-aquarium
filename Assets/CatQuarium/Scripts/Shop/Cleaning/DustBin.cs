using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Shop.Cleaning
{
    /// <summary>
    /// A bin that swept-up dirt goes in. The host checks that one is within reach in
    /// <see cref="PlayerDustpan.RequestEmpty"/>. Needs a solid collider so it can be aimed at.
    /// </summary>
    public class DustBin : MonoBehaviour, IInteractable
    {
        private const string EmptyPrompt = "Dustbin";
        private const string ThrowPrompt = "{Interact}: empty the dustpan";

        public string GetPrompt(PlayerInteractor who)
        {
            return who.Player.GetComponent<PlayerDustpan>().Load > 0 ? ThrowPrompt : EmptyPrompt;
        }

        public void Interact(PlayerInteractor who)
        {
            PlayerDustpan dustpan = who.Player.GetComponent<PlayerDustpan>();
            if (dustpan.Load > 0)
            {
                dustpan.RequestEmpty();
            }
        }
    }
}
