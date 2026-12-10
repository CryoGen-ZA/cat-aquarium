using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// <summary>
    /// Velocity measured from recent positions, ported from Delivery Mayhem. A single frame's movement is unreliable
    /// on a networked object, which may only move on network ticks.
    /// </summary>
    public class ObservedVelocity
    {
        private const int Capacity = 256;

        private readonly Vector3[] _positions = new Vector3[Capacity];
        private readonly float[] _times = new float[Capacity];
        private readonly float _window;
        private int _head;
        private int _count;

        /// <param name="window">Seconds to average over.</param>
        public ObservedVelocity(float window)
        {
            _window = window;
        }

        /// Forgets past positions, so a teleport does not read as speed.
        public void Reset()
        {
            _count = 0;
        }

        /// Records a position and returns the average velocity across the window.
        public Vector3 Sample(Vector3 position, float time)
        {
            _head = (_head + 1) % Capacity;
            _positions[_head] = position;
            _times[_head] = time;
            _count = Mathf.Min(_count + 1, Capacity);

            int oldest = _head;
            for (int i = 1; i < _count; i++)
            {
                oldest = (_head - i + Capacity) % Capacity;
                if (time - _times[oldest] >= _window) break;
            }

            _count = (_head - oldest + Capacity) % Capacity + 1;
            float span = time - _times[oldest];
            return span > 1e-4f ? (position - _positions[oldest]) / span : Vector3.zero;
        }
    }
}
