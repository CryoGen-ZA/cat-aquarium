using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// For placed objects that hold nothing, so can always be picked up.
    public class FreePickUp : MonoBehaviour, IPickUpRule
    {
        public bool CanPickUp => true;
    }
}
