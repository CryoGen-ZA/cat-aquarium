using UnityEngine;

namespace CatQuarium.Core.UI
{
    /// A small board in the world with one line of text. Hidden until it has something to say.
    public class PriceTag : MonoBehaviour
    {
        [SerializeField] private DocumentLabel label;

        /// Writes on the tag and shows it.
        public void Show(string text)
        {
            // Switched on first, as the label has nothing to write to while off.
            gameObject.SetActive(true);
            label.Text = text;
        }

        /// Takes the tag out of sight.
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
