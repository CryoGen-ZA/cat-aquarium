using CatQuarium.Environment.Day;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class MoonTests
    {
        [TestCase(55f, 1f)]
        [TestCase(3f, 0.5f)]
        [TestCase(0f, 0f)]
        [TestCase(-10f, 0f)]
        public void TheSunFadesOutAtTheHorizon(float pitch, float expected)
        {
            Assert.AreEqual(expected, DayLighting.SunFade(pitch), 0.001f);
        }

        [TestCase(12f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(-12.5f, 0.5f)]
        [TestCase(-25f, 1f)]
        public void TheMoonRisesOnceTheSunIsDown(float sunPitch, float expected)
        {
            Assert.AreEqual(expected, DayLighting.MoonRise(sunPitch, -25f), 0.001f);
        }

        [Test]
        public void NoMoonWhenTheSunNeverSets()
        {
            Assert.AreEqual(0f, DayLighting.MoonRise(-1f, 5f));
        }
    }
}
