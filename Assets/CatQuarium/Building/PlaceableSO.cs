using CatQuarium.Economy;
using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Building
{
    /// Something a player can place from the build menu.
    [CreateAssetMenu(menuName = "Cat-Quarium/Placeable", fileName = "Placeable")]
    public class PlaceableSO : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("The build menu column it is listed in.")]
        [SerializeField] private PlaceableCategory category;
        [Tooltip("Width, height and depth in metres. Rebuild the scene after changing.")]
        [SerializeField] private Vector3 size = Vector3.one;
        [Tooltip("What it costs to build, in Fins. Picking it up gives this back.")]
        [SerializeField, Min(0)] private int price;
        [Tooltip("Assigned by the scene builder.")]
        [SerializeField] private NetworkObject prefab;

        public string DisplayName => displayName;
        public PlaceableCategory Category => category;
        public Vector3 Size => size;
        public NetworkObject Prefab => prefab;

        /// What it costs to build, in cents.
        public int Price => Money.FromFins(price);

        /// True if it goes in a shelf slot rather than on the floor.
        public virtual bool GoesInShelfSlot => false;

        protected virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(displayName) || size.x <= 0f || size.y <= 0f || size.z <= 0f)
            {
                Debug.LogError($"{name}: a placeable needs a display name and a positive size.", this);
            }
        }
    }
}
