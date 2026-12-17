using CatQuarium.Core.Events;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Environment.Day
{
    /// The button that ends the day, usable only at night.
    public class EndDayButton : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private DayCycle _cycle;
        private Button _button;

        private void OnEnable()
        {
            _button = document.rootVisualElement.Q<Button>("endDay");
            _button.clicked += EndDay;
            EventBus<DayPhaseChanged>.Subscribe(OnPhaseChanged);
            Refresh();
        }

        private void OnDisable()
        {
            _button.clicked -= EndDay;
            EventBus<DayPhaseChanged>.Unsubscribe(OnPhaseChanged);
        }

        /// Matches the button to the time now, for a player who joined after the last change.
        public void Refresh()
        {
            if (_cycle == null)
            {
                _cycle = FindAnyObjectByType<DayCycle>();
            }

            // The shop can enable before DayCycle.Awake creates its timeline.
            // The first DayPhaseChanged event updates the button once the clock starts.
            Show(_cycle != null && _cycle.didAwake && _cycle.Phase == DayPhase.Night);
        }

        private void OnPhaseChanged(DayPhaseChanged time)
        {
            Show(time.Phase == DayPhase.Night);
        }

        private void Show(bool night)
        {
            _button.SetEnabled(night);
            _button.text = night ? "End of Day" : "End of Day (at night)";
        }

        private void EndDay()
        {
            if (_cycle != null)
            {
                _cycle.RequestEndDay();
            }
        }
    }
}
