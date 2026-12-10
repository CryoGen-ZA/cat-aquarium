using CatQuarium.Shop.Economy;
using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// Something a player can place from the build menu.
    [CreateAssetMenu(menuName = "Cat-Quarium/Placeable", fileName = "Placeable")]
    public class PlaceableSO : ScriptableObject
    {
        [SerializeField] private string displayName;
        [Tooltip("Shown beside it in menus. Optional.")]
        [SerializeField] private Sprite icon;
        [Tooltip("The build menu column it is listed in.")]
        [SerializeField] private PlaceableCategory category;
        [Tooltip("Width, height and depth in metres. Keep it matching the prefab.")]
        [SerializeField] private Vector3 size = Vector3.one;
        [Tooltip("What it costs to build, in Fins. Picking it up gives this back.")]
        [SerializeField, Min(0)] private int price;
        [Tooltip("What it adds to the shop's bills while it is placed.")]
        [SerializeField] private RunningCosts runningCosts;
        [Tooltip("The percentage it adds to the shop's decoration bonus.")]
        [SerializeField, Min(0f)] private float decorationPercent;
        [SerializeField] private NetworkObject prefab;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public PlaceableCategory Category => category;
        public Vector3 Size => size;
        public NetworkObject Prefab => prefab;
        public RunningCosts RunningCosts => runningCosts;
        public float DecorationPercent => decorationPercent;

        /// What it costs to build, in cents.
        public int Price => Money.FromFins(price);

        /// True if it goes in a shelf slot rather than on the floor.
        public virtual bool GoesInShelfSlot => false;

        /// True if it hangs on a wall rather than standing on the floor.
        public virtual bool GoesOnWall => false;

        protected virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(displayName) || size.x <= 0f || size.y <= 0f || size.z <= 0f)
            {
                Debug.LogError($"{name}: a placeable needs a display name and a positive size.", this);
            }

            if (runningCosts.IsNegative)
            {
                Debug.LogError($"{name}: running costs cannot be negative.", this);
            }
        }
    }
}
