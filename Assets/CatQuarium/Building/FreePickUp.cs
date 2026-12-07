using UnityEngine;

namespace CatQuarium.Building
{
    /// For placed objects that hold nothing, so can always be picked up.
    public class FreePickUp : MonoBehaviour, IPickUpRule
    {
        public bool CanPickUp => true;
    }
}
