using CatQuarium.Core.UI;
using UnityEngine;

namespace CatQuarium.Shop.Economy
{
    /// The price tags of one thing in the shop, kept up to date with the price list.
    public abstract class PriceTagGroup : MonoBehaviour
    {
        [Tooltip("In pairs: the front and back of each line.")]
        [SerializeField] private PriceTag[] tags;

        private PriceList _prices;

        protected int LineCount => tags.Length / 2;

        protected virtual void Start()
        {
            // Including inactive: a joining player's price list may not have spawned yet. It reports when it has.
            _prices = FindAnyObjectByType<PriceList>(FindObjectsInactive.Include);
            if (_prices != null)
            {
                _prices.Changed += Refresh;
            }

            Refresh();
        }

        protected virtual void OnDestroy()
        {
            if (_prices != null)
            {
                _prices.Changed -= Refresh;
            }
        }

        /// How a name and its price read on a tag.
        public static string Format(string name, int price)
        {
            return $"{name}  {Money.Format(price)}";
        }

        /// Rewrites every line.
        protected abstract void Refresh();

        /// What one of these sells for.
        protected int PriceOf(ISellable item)
        {
            return _prices != null ? _prices.Get(item) : item.DefaultPrice;
        }

        /// Writes a line on both sides, or hides it when there is no text.
        protected void SetLine(int line, string text)
        {
            for (int side = 0; side < 2; side++)
            {
                PriceTag priceTag = tags[line * 2 + side];
                if (text == null)
                {
                    priceTag.Hide();
                }
                else
                {
                    priceTag.Show(text);
                }
            }
        }
    }
}
