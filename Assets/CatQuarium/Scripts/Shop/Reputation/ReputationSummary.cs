using UnityEngine.UIElements;

namespace CatQuarium.Shop.Reputation
{
    /// The reputation and decoration bonus spelled out, with what they do to customers.
    public class ReputationSummary
    {
        private const float StarSize = 30f;

        private readonly StarRating _stars = new StarRating(StarSize);
        private readonly Label _reputation = new Label();
        private readonly Label _decoration = new Label();
        private readonly Label _effects = new Label();

        public ReputationSummary(VisualElement root)
        {
            root.Clear();
            VisualElement line = new VisualElement();
            line.AddToClassList("reputation__line");
            _reputation.AddToClassList("reputation__title");
            line.Add(_reputation);
            line.Add(_stars);
            root.Add(line);
            _decoration.AddToClassList("app-status");
            root.Add(_decoration);
            _effects.AddToClassList("app-status");
            root.Add(_effects);
        }

        public void Show(ShopReputation shop)
        {
            _stars.Show(shop.Stars);
            _reputation.text = $"Reputation {shop.Stars:0.0} / 5";
            _decoration.text = $"Decoration bonus +{shop.Decoration:0}%  (decorations +{shop.FromDecorations:0}%, "
                + $"display tank +{shop.FromDisplayTanks:0}%)";
            _effects.text = $"Customers come {Compare(shop.Visitors)}, want {Compare(shop.Wants)} and accept prices "
                + $"{Compare(shop.Prices)}.";
        }

        // A multiplier as the difference it makes.
        private static string Compare(float multiplier)
        {
            int percent = UnityEngine.Mathf.RoundToInt((multiplier - 1f) * 100f);
            return percent == 0 ? "as usual" : percent > 0 ? $"{percent}% more" : $"{-percent}% less";
        }
    }
}
