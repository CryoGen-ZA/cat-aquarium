using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// <summary>
    /// Something hung on a wall, such as a poster. Its prefab's origin is the middle of its back, facing forward, and
    /// its size is width, height and how far it stands out.
    /// </summary>
    [CreateAssetMenu(menuName = "Cat-Quarium/Wall Item", fileName = "WallItem")]
    public class WallItemSO : PlaceableSO
    {
        public override bool GoesOnWall => true;
    }
}
