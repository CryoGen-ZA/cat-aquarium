using CatQuarium.Aquatics.Fishing;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishSwimmingTests
    {
        private const float Step = 0.05f;

        [Test]
        public void AFishMostlyCruisesAndSometimesSprints()
        {
            FishSwimming swimming = new FishSwimming();
            int samples = 0;
            int sprinting = 0;
            float hardest = 0f;
            for (float time = 0f; time < 120f; time += Step)
            {
                float sprint = swimming.Sprint(time, 3);
                Assert.That(sprint, Is.InRange(0f, 1f));
                hardest = Mathf.Max(hardest, sprint);
                sprinting += sprint > 0f ? 1 : 0;
                samples++;
            }

            Assert.Greater(hardest, 0.95f);
            Assert.That((float)sprinting / samples, Is.InRange(0.05f, 0.25f));
        }

        [Test]
        public void FishDoNotSprintTogether()
        {
            FishSwimming swimming = new FishSwimming();
            int together = 0;
            int samples = 0;
            for (float time = 0f; time < 120f; time += Step)
            {
                together += swimming.Sprint(time, 0) > 0f && swimming.Sprint(time, 1) > 0f ? 1 : 0;
                samples++;
            }

            Assert.Less((float)together / samples, 0.08f);
        }

        [Test]
        public void ASprintIsFasterThanCruising()
        {
            FishSwimming swimming = new FishSwimming();

            Assert.AreEqual(swimming.CruiseSpeed, swimming.Speed(0f), 0.0001f);
            Assert.AreEqual(swimming.CruiseSpeed * swimming.SprintStrength, swimming.Speed(1f), 0.0001f);
        }
    }
}
