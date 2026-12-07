using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Economy
{
    /// The business's balance, in the corner of the screen.
    public class FinsHud : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private BusinessAccount _account;
        private VisualElement _counter;
        private Label _amount;
        private int _shown;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            _counter = root.Q("finsCounter");
            _amount = root.Q<Label>("finsAmount");
            _shown = -1;
            if (_account == null)
            {
                // A scene object is inactive until the session spawns it.
                _account = FindAnyObjectByType<BusinessAccount>(FindObjectsInactive.Include);
            }

            if (_account != null && _account.Config.FinIcon != null)
            {
                root.Q("finsIcon").style.backgroundImage = new StyleBackground(_account.Config.FinIcon);
            }
        }

        private void Update()
        {
            if (_account == null || !_account.IsSpawned || _account.Balance == _shown) return;

            _shown = _account.Balance;
            _amount.text = $"{_shown.ToString("N0", CultureInfo.InvariantCulture)} Fins";
            _counter.RemoveFromClassList("hidden");
        }
    }
}
