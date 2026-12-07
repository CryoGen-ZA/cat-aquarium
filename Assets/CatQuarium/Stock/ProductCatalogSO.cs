using System;
using System.Collections.Generic;
using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Stock
{
    /// Every product, and the crates they arrive in. Products are referred to over the network by position.
    [CreateAssetMenu(menuName = "Cat-Quarium/Product Catalog", fileName = "ProductCatalog")]
    public class ProductCatalogSO : ScriptableObject
    {
        [SerializeField] private ProductSO[] products = Array.Empty<ProductSO>();
        [Tooltip("Seconds between items while the button is held.")]
        [SerializeField] private float unloadInterval = 0.25f;
        [Tooltip("Width, height and depth in metres. Rebuild the scene after changing.")]
        [SerializeField] private Vector3 crateSize = new Vector3(0.55f, 0.35f, 0.4f);
        [Tooltip("Assigned by the scene builder.")]
        [SerializeField] private NetworkObject cratePrefab;

        public IReadOnlyList<ProductSO> Products => products;
        public float UnloadInterval => unloadInterval;
        public Vector3 CrateSize => crateSize;
        public NetworkObject CratePrefab => cratePrefab;

        private void OnValidate()
        {
            if (products.Length == 0 || Array.IndexOf(products, null) >= 0)
            {
                Debug.LogError($"{name}: needs a list of products with no empty slots.", this);
            }

            if (unloadInterval <= 0f || crateSize.x <= 0f || crateSize.y <= 0f || crateSize.z <= 0f)
            {
                Debug.LogError($"{name}: the unload interval and crate size must be positive.", this);
            }
        }
    }
}
