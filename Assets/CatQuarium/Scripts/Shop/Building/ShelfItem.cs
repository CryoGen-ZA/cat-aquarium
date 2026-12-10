using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// Remembers, on the host, which shelf an item stands on.
    public class ShelfItem : MonoBehaviour
    {
        public TankShelf Shelf { get; set; }
    }
}
