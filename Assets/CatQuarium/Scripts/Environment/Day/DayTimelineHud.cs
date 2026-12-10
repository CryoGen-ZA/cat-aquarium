using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// The bar showing the whole day: its parts, the icons of events that have one, and a marker for the time now.
    /// </summary>
    public class DayTimelineHud : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private DayCycle _cycle;
        private VisualElement _bar;
        private VisualElement _marker;
        private Label _dayLabel;
        private bool _laidOut;
        private int _shownDay;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            _bar = root.Q("dayBar");
            _marker = root.Q("dayMarker");
            _dayLabel = root.Q<Label>("dayLabel");
            _laidOut = false;
            _shownDay = 0;
            if (_cycle == null)
            {
                // A scene object is inactive until the session spawns it.
                _cycle = FindAnyObjectByType<DayCycle>(FindObjectsInactive.Include);
            }
        }

        private void Update()
        {
            if (_cycle == null || _cycle.Day == 0) return;

            if (!_laidOut)
            {
                LayOut();
            }

            if (_cycle.Day != _shownDay)
            {
                _shownDay = _cycle.Day;
                _dayLabel.text = $"Day {_shownDay}";
            }

            Place(_marker, _cycle.Position);
        }

        // Done at runtime, so changing the lengths or events needs no rebuild.
        private void LayOut()
        {
            _laidOut = true;
            foreach (DayPhase phase in Enum.GetValues(typeof(DayPhase)))
            {
                float start = _cycle.PositionOf(phase, 0f);
                float end = _cycle.PositionOf(phase, 1f);
                VisualElement segment = Add($"day-segment day-segment--{phase.ToString().ToLowerInvariant()}");
                Place(segment, start);
                segment.style.width = Length.Percent((end - start) * 100f);

                Sprite icon = _cycle.Config.IconFor(phase);
                if (icon != null)
                {
                    AddIcon("day-icon", icon, (start + end) * 0.5f);
                }
            }

            foreach (DayTimedEvent timed in _cycle.Config.Events)
            {
                if (timed.Icon == null) continue;

                AddIcon("day-event-icon", timed.Icon, _cycle.PositionOf(timed.Phase, timed.At)).name = timed.Name;
            }

            _marker.BringToFront();
        }

        private VisualElement AddIcon(string classes, Sprite sprite, float position)
        {
            VisualElement icon = Add(classes);
            icon.style.backgroundImage = new StyleBackground(sprite);
            Place(icon, position);
            return icon;
        }

        private VisualElement Add(string classes)
        {
            VisualElement element = new VisualElement();
            foreach (string name in classes.Split(' '))
            {
                element.AddToClassList(name);
            }

            _bar.Add(element);
            return element;
        }

        // Moves something along the bar.
        private static void Place(VisualElement item, float position)
        {
            item.style.left = Length.Percent(position * 100f);
        }
    }
}
