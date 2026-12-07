using UnityEngine;

namespace CatQuarium.Building
{
    /// Lets a placed object say which item of the build menu it is.
    public class PlacedItem : MonoBehaviour
    {
        [SerializeField] private PlaceableSO item;

        public PlaceableSO Item => item;
    }
}
