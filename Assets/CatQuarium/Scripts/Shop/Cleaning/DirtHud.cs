using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Cleaning
{
    /// Warns on screen when the shop floor is dirty enough to matter.
    public class DirtHud : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private ShopDirt _dirt;
        private Label _warning;
        private DirtLevel _shown;

        private void OnEnable()
        {
            _warning = document.rootVisualElement.Q<Label>("dirtWarning");
            _shown = DirtLevel.Clean;
        }

        private void Update()
        {
            if (_dirt == null)
            {
                // A scene object is inactive until the session spawns it.
                _dirt = FindAnyObjectByType<ShopDirt>();
                return;
            }

            DirtLevel level = _dirt.Level;
            if (level == _shown) return;

            _shown = level;
            _warning.text = level == DirtLevel.Filthy
                ? "The floor is filthy: no customers will come in"
                : "The floor is dirty";
            _warning.EnableInClassList("hidden", level == DirtLevel.Clean);
        }
    }
}
