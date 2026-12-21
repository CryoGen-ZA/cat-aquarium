using CatQuarium.Shop.Building;
using CatQuarium.Shop.Economy;
using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// Lets a stocked product shelf spot be priced.
    public class PriceSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private ShelfSlot slot;
        [SerializeField] private ProductCatalogSO catalog;

        public string GetPrompt(PlayerInteractor who)
        {
            return who.Hands.IsFree && !Stock.IsEmpty ? "{Interact}: set price" : null;
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<PricePanel>().Open(catalog.Products[Stock.Product]);
        }

        private SpotStock Stock => ((ProductShelf)slot.Shelf).GetStock(slot.Index);
    }
}
