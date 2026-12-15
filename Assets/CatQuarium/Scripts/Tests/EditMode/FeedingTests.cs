using CatQuarium.Aquatics.Tanks;
using CatQuarium.Core.Save;
using CatQuarium.Environment.Day;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FeedingTests
    {
        [TestCase(3, DayPhase.Morning, 6)]
        [TestCase(3, DayPhase.Afternoon, -1)]
        [TestCase(3, DayPhase.Night, 7)]
        public void TanksAreFedInTheMorningAndAtNight(int day, DayPhase phase, int key)
        {
            Assert.AreEqual(key, FeedingRules.OpenKey(day, phase));
        }

        [Test]
        public void AFedTankIsNotHungryUntilTheNextWindow()
        {
            Assert.IsTrue(FeedingRules.IsHungry(2, 3, DayPhase.Morning, -1));
            Assert.IsFalse(FeedingRules.IsHungry(2, 3, DayPhase.Morning, 6));
            Assert.IsFalse(FeedingRules.IsHungry(2, 3, DayPhase.Afternoon, 6));
            Assert.IsTrue(FeedingRules.IsHungry(2, 3, DayPhase.Night, 6));
            Assert.IsFalse(FeedingRules.IsHungry(0, 3, DayPhase.Morning, -1), "an empty tank has nobody to feed");
        }

        [Test]
        public void AWindowClosesWhenTheNextPartOfTheDayBegins()
        {
            int morning = FeedingRules.ClosedBefore(3, DayPhase.Morning);
            int afternoon = FeedingRules.ClosedBefore(3, DayPhase.Afternoon);
            int night = FeedingRules.ClosedBefore(3, DayPhase.Night);
            int nextMorning = FeedingRules.ClosedBefore(4, DayPhase.Morning);

            Assert.AreEqual(6, morning);
            Assert.AreEqual(7, afternoon);
            Assert.AreEqual(7, night, "the night window is still open at night");
            Assert.AreEqual(8, nextMorning);
        }

        [Test]
        public void OnlyUnfedWindowsAreMissed()
        {
            // Settled up to the morning of day 3; the morning window (6) closes unfed.
            Assert.AreEqual(1, FeedingRules.Missed(6, 7, -1));
            Assert.AreEqual(0, FeedingRules.Missed(6, 7, 6));
            // A whole day passes: morning fed, night missed.
            Assert.AreEqual(1, FeedingRules.Missed(6, 8, 6));
            Assert.AreEqual(2, FeedingRules.Missed(6, 8, 4), "feeding in an older window does not count");
            Assert.AreEqual(0, FeedingRules.Missed(6, 6, -1));
            Assert.AreEqual(0, FeedingRules.Missed(-1, 8, -1), "a tank that never began counting misses nothing");
        }

        private const float Frame = 1f / 60f;

        [Test]
        public void AFastStrokeDownIsAJerkOnceTheHandStopsOrTurns()
        {
            JerkMeter meter = new JerkMeter(60f, 700f, 2);

            Assert.IsFalse(meter.Add(-40f, Frame));
            Assert.IsFalse(meter.Add(-40f, Frame), "the stroke is still going");
            Assert.IsTrue(meter.Add(30f, Frame));

            meter.Add(-90f, Frame);
            bool ended = false;
            for (int i = 0; i < 10; i++)
            {
                ended |= meter.Add(0f, Frame);
            }

            Assert.IsTrue(ended);
            Assert.IsTrue(meter.Done);
            Assert.AreEqual(1f, meter.Progress);
        }

        [Test]
        public void SlowShortOrUpwardStrokesShakeNothingOut()
        {
            JerkMeter meter = new JerkMeter(60f, 700f, 2);

            // Far enough, but slow.
            for (int i = 0; i < 60; i++)
            {
                meter.Add(-5f, Frame);
            }

            meter.Add(5f, Frame);
            // Fast, but short.
            meter.Add(-30f, Frame);
            meter.Add(30f, Frame);
            // Upwards, then still.
            meter.Add(200f, Frame);
            for (int i = 0; i < 10; i++)
            {
                meter.Add(0f, Frame);
            }

            Assert.AreEqual(0, meter.Jerks);
        }

        [Test]
        public void FeedingSurvivesASave()
        {
            SaveData data = new SaveData();
            data.breeding.Add(new SavedBreedingTank { feeding = new SavedFeeding { fedKey = 6, settled = 7 } });

            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));

            Assert.AreEqual(6, read.breeding[0].feeding.fedKey);
            Assert.AreEqual(7, read.breeding[0].feeding.settled);
        }

        [Test]
        public void ASaveFromBeforeFeedingLeavesTheTankUnsettled()
        {
            SavedFeeding old = JsonUtility.FromJson<SavedTank>("{\"slot\":1,\"item\":\"Tank\",\"dirt\":0.2}").feeding;

            Assert.AreEqual(-1, old.fedKey);
            Assert.AreEqual(-1, old.settled);
        }
    }
}
