using System.Collections.Generic;
using CatQuarium.Core.Events;

namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// Turns the time since morning into parts of the day, and announces on the event bus what has been reached.
    /// </summary>
    public class DayTimeline
    {
        private readonly float _morning;
        private readonly float _afternoon;
        private readonly float _night;
        private readonly IReadOnlyList<DayTimedEvent> _events;

        private float _elapsed;

        public DayTimeline(float morning, float afternoon, float night, IReadOnlyList<DayTimedEvent> events)
        {
            _morning = morning;
            _afternoon = afternoon;
            _night = night;
            _events = events;
        }

        /// Seconds from the start of morning until night stops advancing.
        public float Length => _morning + _afternoon + _night;

        /// The day last observed, or 0 before any.
        public int Day { get; private set; }

        /// The part of the day last observed.
        public DayPhase Phase { get; private set; }

        public DayPhase PhaseAt(float elapsed)
        {
            if (elapsed < _morning) return DayPhase.Morning;
            return elapsed < _morning + _afternoon ? DayPhase.Afternoon : DayPhase.Night;
        }

        /// Where a time falls along the day as it is played, from 0 to 1.
        public float PositionAt(float elapsed)
        {
            return elapsed < Length ? elapsed / Length : 1f;
        }

        /// Where a point in a part of the day falls along it, from 0 to 1.
        public float PositionOf(DayPhase phase, float at)
        {
            return PositionAt(TimeOf(phase, at));
        }

        /// How far through the whole day a time is, from 0 to 1, giving each part an equal third whatever its length.
        public float ProgressAt(float elapsed)
        {
            DayPhase phase = PhaseAt(elapsed);
            float progress = (elapsed - StartOf(phase)) / LengthOf(phase);
            return ((int)phase + (progress < 1f ? progress : 1f)) / 3f;
        }

        /// The time at which <see cref="ProgressAt"/> gives a progress from 0 to 1; the same mapping the other way.
        public float ElapsedAt(float progress)
        {
            float scaled = progress <= 0f ? 0f : progress >= 1f ? 3f : progress * 3f;
            int part = scaled < 3f ? (int)scaled : 2;
            return TimeOf((DayPhase)part, scaled - part);
        }

        /// <summary>
        /// Publishes everything reached since the last observation.
        /// </summary>
        /// <remarks>
        /// A first observation part way through a day announces only the current part, not what has passed.
        /// </remarks>
        public void Observe(int day, float elapsed)
        {
            if (day == Day && elapsed == _elapsed) return;

            bool joining = Day == 0 && elapsed > 0f;
            bool newDay = day != Day;
            DayPhase current = PhaseAt(elapsed);
            DayPhase first = joining ? current : newDay ? DayPhase.Morning : Phase;
            DayPhase previous = Phase;
            float from = joining ? elapsed : newDay ? -1f : _elapsed;

            // Recorded first, so a subscriber asking for the current time gets this one.
            Day = day;
            Phase = current;
            _elapsed = elapsed;

            for (DayPhase phase = first; phase <= current; phase++)
            {
                if (newDay || phase != previous)
                {
                    EventBus<DayPhaseChanged>.Publish(new DayPhaseChanged(day, phase));
                }

                PublishEvents(day, phase, from, elapsed);
            }
        }

        /// Forgets what was observed, as when leaving a session.
        public void Reset()
        {
            Day = 0;
            Phase = DayPhase.Morning;
            _elapsed = 0f;
        }

        private void PublishEvents(int day, DayPhase phase, float from, float to)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                DayTimedEvent timed = _events[i];
                if (timed.Phase != phase) continue;

                float time = TimeOf(phase, timed.At);
                if (time > from && time <= to)
                {
                    EventBus<DayEventReached>.Publish(new DayEventReached(day, phase, timed.Name));
                }
            }
        }

        private float TimeOf(DayPhase phase, float at)
        {
            return StartOf(phase) + LengthOf(phase) * at;
        }

        private float StartOf(DayPhase phase)
        {
            if (phase == DayPhase.Morning) return 0f;
            return phase == DayPhase.Afternoon ? _morning : _morning + _afternoon;
        }

        private float LengthOf(DayPhase phase)
        {
            if (phase == DayPhase.Morning) return _morning;
            return phase == DayPhase.Afternoon ? _afternoon : _night;
        }
    }
}
