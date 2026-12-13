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

        [Test]
        public void ShakingNeedsLongStrokesBackAndForth()
        {
            ShakeMeter meter = new ShakeMeter(50f, 3);

            // Short wiggles do not count.
            for (int i = 0; i < 20; i++)
            {
                meter.Add(i % 2 == 0 ? 10f : -10f);
            }

            Assert.AreEqual(0, meter.Shakes);

            // Each long stroke ended by a reversal counts once: 3 shakes need 4 strokes.
            for (int i = 0; i < 4; i++)
            {
                meter.Add(i % 2 == 0 ? 60f : -60f);
            }

            Assert.AreEqual(3, meter.Shakes);
            Assert.IsTrue(meter.Done);
            Assert.AreEqual(1f, meter.Progress);
        }

        [Test]
        public void ShakingOneWayIsNotShaking()
        {
            ShakeMeter meter = new ShakeMeter(50f, 2);
            for (int i = 0; i < 100; i++)
            {
                meter.Add(20f);
            }

            Assert.AreEqual(0, meter.Shakes);
            Assert.Less(meter.Progress, 0.5f);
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
