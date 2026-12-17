using NUnit.Framework;

namespace CatQuarium.Core.DevConsole.Tests.Editor
{
    public class FrameStatsTests
    {
        [Test]
        public void EmptyStatsReadZero()
        {
            var stats = new FrameStats(10);
            Assert.AreEqual(0f, stats.AverageFps);
            Assert.AreEqual(0f, stats.OnePercentLowFps);
        }

        [Test]
        public void AverageIsFramesOverTotalTime()
        {
            var stats = new FrameStats(10);
            stats.Add(0.01f);
            stats.Add(0.03f);
            Assert.AreEqual(50f, stats.AverageFps, 0.01f);
        }

        [Test]
        public void OnePercentLowAveragesTheSlowestHundredth()
        {
            var stats = new FrameStats(1000);
            for (int i = 0; i < 198; i++)
            {
                stats.Add(0.01f);
            }
            stats.Add(0.05f);
            stats.Add(0.03f);

            // 200 frames: the slowest 2 are 0.05 and 0.03 s, 0.04 s on average.
            Assert.AreEqual(25f, stats.OnePercentLowFps, 0.01f);
        }

        [Test]
        public void FewFramesUseTheSlowestOne()
        {
            var stats = new FrameStats(1000);
            stats.Add(0.01f);
            stats.Add(0.02f);
            Assert.AreEqual(50f, stats.OnePercentLowFps, 0.01f);
        }

        [Test]
        public void OldestFramesAreDroppedOnceFull()
        {
            var stats = new FrameStats(2);
            stats.Add(1f);
            stats.Add(0.01f);
            stats.Add(0.01f);
            Assert.AreEqual(2, stats.Count);
            Assert.AreEqual(100f, stats.AverageFps, 0.01f);
        }
    }
}
