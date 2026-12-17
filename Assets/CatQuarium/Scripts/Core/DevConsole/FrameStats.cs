using System;

namespace CatQuarium.Core.DevConsole
{
    /// Rolling record of the most recent frame times, for the average and the 1% low frame rate.
    public sealed class FrameStats
    {
        private readonly float[] _times;
        private readonly float[] _sorted;
        private int _next;
        private int _count;

        /// How many of the most recent frames are kept.
        public FrameStats(int capacity)
        {
            _times = new float[Math.Max(1, capacity)];
            _sorted = new float[_times.Length];
        }

        /// How many frames are recorded now.
        public int Count => _count;

        /// Frames per second over all recorded frames; zero when there are none.
        public float AverageFps
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < _count; i++)
                {
                    total += _times[i];
                }
                return total > 0f ? _count / total : 0f;
            }
        }

        /// Frames per second over the slowest 1% of the recorded frames (at least one frame); zero when there are none.
        public float OnePercentLowFps
        {
            get
            {
                if (_count == 0) return 0f;

                Array.Copy(_times, _sorted, _count);
                Array.Sort(_sorted, 0, _count);
                int worst = Math.Max(1, _count / 100);
                float total = 0f;
                for (int i = _count - worst; i < _count; i++)
                {
                    total += _sorted[i];
                }
                return total > 0f ? worst / total : 0f;
            }
        }

        /// Records one frame's duration in seconds, replacing the oldest once full.
        public void Add(float seconds)
        {
            _times[_next] = seconds;
            _next = (_next + 1) % _times.Length;
            if (_count < _times.Length)
            {
                _count++;
            }
        }

        /// Forgets every recorded frame.
        public void Clear()
        {
            _next = 0;
            _count = 0;
        }
    }
}
