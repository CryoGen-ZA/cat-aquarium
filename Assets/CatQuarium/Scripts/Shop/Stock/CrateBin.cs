using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// A bin that takes empty crates. It only marks the spot: <see cref="PlayerCarrier"/> checks for it on the host.
    /// Needs a solid collider so a carrying player can aim at it.
    /// </summary>
    public class CrateBin : MonoBehaviour
    {
    }
}
