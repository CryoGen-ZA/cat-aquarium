using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Reputation
{
    /// The shop's reputation as stars, under its money in the corner of the screen.
    public class ReputationHud : MonoBehaviour
    {
        private const float StarSize = 26f;

        [SerializeField] private UIDocument document;

        private ShopReputation _reputation;
        private VisualElement _holder;
        private StarRating _stars;

        private void OnEnable()
        {
            _holder = document.rootVisualElement.Q("reputationCounter");
            _holder.Clear();
            _stars = new StarRating(StarSize);
            _holder.Add(_stars);
            _holder.AddToClassList("hidden");
        }

        private void Update()
        {
            if (_reputation == null)
            {
                // A scene object is inactive until the session spawns it.
                _reputation = FindAnyObjectByType<ShopReputation>();
                return;
            }

            if (!_reputation.IsSpawned) return;

            _stars.Show(_reputation.Stars);
            _holder.RemoveFromClassList("hidden");
        }
    }
}
