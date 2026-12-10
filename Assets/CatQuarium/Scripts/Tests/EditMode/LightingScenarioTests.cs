using CatQuarium.Environment.Day;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class LightingScenarioTests
    {
        [TestCase(0f, "Morning", "Midday", 0f)]
        [TestCase(0.225f, "Morning", "Midday", 0.5f)]
        [TestCase(0.4f, "Morning", "Midday", 1f)]
        [TestCase(0.59f, "Midday", "Evening", 0.5f)]
        [TestCase(0.89f, "Evening", "Night", 0.5f)]
        [TestCase(1f, "Evening", "Night", 1f)]
        public void BlendsTheBakesEitherSide(float progress, string from, string to, float blend)
        {
            (string From, string To, float Blend) at = LightingScenarios.At(progress);

            Assert.AreEqual(from, at.From);
            Assert.AreEqual(to, at.To);
            Assert.AreEqual(blend, at.Blend, 0.001f);
        }
    }
}
