using FishNet;
using UnityEngine;

namespace CatQuarium.Shop.Cleaning
{
    /// A customer's muddy paws: now and then, as it walks around indoors, it leaves some dirt behind. Host only.
    public class DirtTracker : MonoBehaviour
    {
        private ShopDirt _dirt;
        private Vector3 _last;
        private float _walked;

        private void Start()
        {
            _last = transform.position;
        }

        private void Update()
        {
            if (!InstanceFinder.IsServerStarted) return;

            if (_dirt == null)
            {
                _dirt = FindAnyObjectByType<ShopDirt>();
                return;
            }

            Vector3 position = transform.position;
            float moved = Vector3.Distance(position, _last);
            _last = position;
            if (!_dirt.IsInShop(position)) return;

            _walked += moved;
            if (_walked < _dirt.Config.StepMetres) return;

            _walked = 0f;
            if (Random.value < _dirt.Config.SpotChance)
            {
                // Turned any way: grime has no direction.
                _dirt.Add(position, Random.Range(0f, 360f));
            }
        }
    }
}
