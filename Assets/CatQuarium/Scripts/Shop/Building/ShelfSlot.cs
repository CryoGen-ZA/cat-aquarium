using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// The aimable spot of one shelf slot. Its transform is where the base of whatever goes there sits.
    public class ShelfSlot : MonoBehaviour
    {
        [SerializeField] private NetworkBehaviour shelf;
        [SerializeField] private int index;

        public NetworkBehaviour Shelf => shelf;
        public int Index => index;
    }
}
