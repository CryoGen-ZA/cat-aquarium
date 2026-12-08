using CatQuarium.Building;
using CatQuarium.Economy;
using CatQuarium.Interaction;
using UnityEngine;

namespace CatQuarium.Stock
{
    /// Lets a stocked product shelf spot be priced.
    public class PriceSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private ShelfSlot slot;
        [SerializeField] private ProductCatalogSO catalog;

        public string GetPrompt(PlayerInteractor who)
        {
            return who.Hands.IsFree && !Stock.IsEmpty ? "E: set price" : null;
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<PricePanel>().Open(catalog.Products[Stock.Product]);
        }

        private SpotStock Stock => ((ProductShelf)slot.Shelf).GetStock(slot.Index);
    }
}
