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
    /// Counts shakes: how often the movement fed to it reverses direction after going far enough. Not network state.
    /// </summary>
    public class ShakeMeter
    {
        private readonly float _distance;
        private readonly int _needed;
        private float _travel;
        private int _direction;

        public ShakeMeter(float distance, int needed)
        {
            _distance = distance;
            _needed = needed;
        }

        public int Shakes { get; private set; }
        public bool Done => Shakes >= _needed;
        /// From 0 to 1. A stroke under way shows as at most half a shake: it is only a shake once it reverses.
        public float Progress => Done
            ? 1f
            : Mathf.Clamp01((Shakes + 0.5f * Mathf.Clamp01(Mathf.Abs(_travel) / _distance)) / _needed);

        /// Adds a movement along one axis, in any unit as long as it is the one the distance uses.
        public void Add(float movement)
        {
            if (movement == 0f || Done) return;

            int direction = movement > 0f ? 1 : -1;
            if (direction != _direction)
            {
                // A reversal after a long enough stroke is one shake.
                if (_direction != 0 && Mathf.Abs(_travel) >= _distance)
                {
                    Shakes++;
                }

                _direction = direction;
                _travel = 0f;
            }

            _travel += movement;
        }
    }
}
