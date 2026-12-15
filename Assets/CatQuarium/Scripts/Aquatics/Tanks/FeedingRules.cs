using CatQuarium.Environment.Day;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// When tanks are fed. Each day has two feeding windows, the morning and the night, each numbered by a key:
    /// the morning of day d is 2d and its night is 2d+1. A window is open during its phase and closed after it.
    /// </summary>
    public static class FeedingRules
    {
        /// The key of the window now open, or -1 in the afternoon.
        public static int OpenKey(int day, DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Morning: return day * 2;
                case DayPhase.Night: return day * 2 + 1;
                default: return -1;
            }
        }

        /// Every window with a key below this one has closed.
        public static int ClosedBefore(int day, DayPhase phase)
        {
            return day * 2 + (phase == DayPhase.Morning ? 0 : 1);
        }

        /// How many windows closed unfed since the last settling. A tank is fed in only one window at a time.
        public static int Missed(int settled, int closedBefore, int fedKey)
        {
            if (settled < 0 || closedBefore <= settled) return 0;

            int missed = closedBefore - settled;
            return fedKey >= settled && fedKey < closedBefore ? missed - 1 : missed;
        }

        /// Whether a tank with fish in it is waiting to be fed.
        public static bool IsHungry(int fishCount, int day, DayPhase phase, int fedKey)
        {
            int open = OpenKey(day, phase);
            return fishCount > 0 && open >= 0 && fedKey != open;
        }
    }

    /// <summary>
    /// Counts jerks of a shaker: downward strokes that go far enough, fast enough. A stroke ends when the hand stops or
    /// turns back up. Not network state.
    /// </summary>
    public class JerkMeter
    {
        // Seconds without movement that end a stroke.
        private const float Pause = 0.08f;

        private readonly float _distance;
        private readonly float _speed;
        private readonly int _needed;
        private float _travel;
        private float _time;
        private float _still;

        public JerkMeter(float distance, float speed, int needed)
        {
            _distance = distance;
            _speed = speed;
            _needed = needed;
        }

        public int Jerks { get; private set; }
        public bool Done => Jerks >= _needed;
        /// From 0 to 1.
        public float Progress => Mathf.Clamp01((float)Jerks / _needed);

        /// <summary>
        /// Adds one frame's vertical movement, up positive, in any unit as long as it is the one the distance and the
        /// speed use.
        /// </summary>
        /// <returns>Whether this ended a jerk.</returns>
        public bool Add(float movement, float seconds)
        {
            if (Done) return false;

            if (movement < 0f)
            {
                // A short hesitation is part of the stroke, and slows it.
                _time += _still + seconds;
                _still = 0f;
                _travel -= movement;
                return false;
            }

            if (_travel <= 0f) return false;

            if (movement == 0f)
            {
                _still += seconds;
                if (_still < Pause) return false;
            }

            bool jerk = _travel >= _distance && _travel >= _speed * _time;
            _travel = 0f;
            _time = 0f;
            _still = 0f;
            if (jerk)
            {
                Jerks++;
            }

            return jerk;
        }
    }
}
