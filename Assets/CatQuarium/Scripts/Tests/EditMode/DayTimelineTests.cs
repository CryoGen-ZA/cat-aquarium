using System.Collections.Generic;
using CatQuarium.Environment.Day;
using CatQuarium.Core.Events;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class DayTimelineTests
    {
        private readonly List<string> _log = new List<string>();
        private DayTimeline _timeline;

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear();
            _log.Clear();
            EventBus<DayPhaseChanged>.Subscribe(time => _log.Add($"{time.Day} {time.Phase}"));
            EventBus<DayEventReached>.Subscribe(reached => _log.Add(reached.Name));
            _timeline = new DayTimeline(10f, 20f, 4f, new[]
            {
                new DayTimedEvent("open", DayPhase.Morning, 0f),
                new DayTimedEvent("lunch", DayPhase.Afternoon, 0.5f),
                new DayTimedEvent("dark", DayPhase.Night, 1f)
            });
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
        }

        [Test]
        public void PartsFollowTheirLengthsAndNightHolds()
        {
            Assert.AreEqual(DayPhase.Morning, _timeline.PhaseAt(9.9f));
            Assert.AreEqual(DayPhase.Afternoon, _timeline.PhaseAt(10f));
            Assert.AreEqual(DayPhase.Night, _timeline.PhaseAt(30f));
            Assert.AreEqual(DayPhase.Night, _timeline.PhaseAt(1000f));
            Assert.AreEqual(1f, _timeline.ProgressAt(1000f), 0.001f);
        }

        [Test]
        public void PositionsOnTheBarFollowTheLengths()
        {
            Assert.AreEqual(0f, _timeline.PositionOf(DayPhase.Morning, 0f), 0.001f);
            Assert.AreEqual(20f / 34f, _timeline.PositionOf(DayPhase.Afternoon, 0.5f), 0.001f);
            Assert.AreEqual(1f, _timeline.PositionOf(DayPhase.Night, 1f), 0.001f);
            Assert.AreEqual(0.5f, _timeline.PositionAt(17f), 0.001f);
            Assert.AreEqual(1f, _timeline.PositionAt(1000f), 0.001f);
        }

        [Test]
        public void EverythingIsAnnouncedOnceInOrder()
        {
            foreach (float elapsed in new[] { 0f, 0f, 5f, 12f, 20f, 25f, 34f, 34f })
            {
                _timeline.Observe(1, elapsed);
            }

            CollectionAssert.AreEqual(
                new[] { "1 Morning", "open", "1 Afternoon", "lunch", "1 Night", "dark" }, _log);
        }

        [Test]
        public void ALongStepSkipsNothing()
        {
            _timeline.Observe(1, 0f);
            _timeline.Observe(1, 34f);

            CollectionAssert.AreEqual(
                new[] { "1 Morning", "open", "1 Afternoon", "lunch", "1 Night", "dark" }, _log);
        }

        [Test]
        public void ANewDayAnnouncesAgain()
        {
            _timeline.Observe(1, 0f);
            _timeline.Observe(1, 34f);
            _log.Clear();
            _timeline.Observe(2, 0f);

            CollectionAssert.AreEqual(new[] { "2 Morning", "open" }, _log);
        }

        [Test]
        public void ALateJoinerHearsOnlyTheCurrentPart()
        {
            _timeline.Observe(3, 25f);

            CollectionAssert.AreEqual(new[] { "3 Afternoon" }, _log);
        }
    }
}
