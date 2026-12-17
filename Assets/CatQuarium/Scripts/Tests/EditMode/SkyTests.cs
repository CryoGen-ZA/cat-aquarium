using System.Text.RegularExpressions;
using CatQuarium.Environment.Day;
using CatQuarium.Environment.Sky;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CatQuarium.Tests.EditMode
{
    public class SkyTests
    {
        private readonly DayTimeline _timeline = new DayTimeline(10f, 20f, 4f, new DayTimedEvent[0]);

        [TestCase(0f)]
        [TestCase(0.1f)]
        [TestCase(1f / 3f)]
        [TestCase(0.5f)]
        [TestCase(0.9f)]
        [TestCase(1f)]
        public void ElapsedAtIsTheInverseOfProgressAt(float progress)
        {
            Assert.AreEqual(progress, _timeline.ProgressAt(_timeline.ElapsedAt(progress)), 0.0001f);
        }

        [Test]
        public void ElapsedAtStaysWithinTheDay()
        {
            Assert.AreEqual(0f, _timeline.ElapsedAt(-1f));
            Assert.AreEqual(_timeline.Length, _timeline.ElapsedAt(2f));
        }

        [TestCase(55f, 0f)]
        [TestCase(10f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(-2f, 1f)]
        [TestCase(-14f, 0f)]
        [TestCase(-25f, 0f)]
        public void DuskColoursTheSkyAroundTheHorizon(float sunPitch, float expected)
        {
            Assert.AreEqual(expected, SkyRenderer.Twilight(sunPitch), 0.001f);
        }

        [Test]
        public void DuskFadesInAndOutWithoutJumps()
        {
            Assert.That(SkyRenderer.Twilight(5f), Is.InRange(0.01f, 0.99f));
            Assert.That(SkyRenderer.Twilight(-8f), Is.InRange(0.01f, 0.99f));
        }

        [TestCase(0.0, 0.0f)]
        [TestCase(250.0, 0.5f)]
        [TestCase(-30.0, 0.7f)]
        [TestCase(1000000000025.0, 0.25f)]
        public void WindCarriesNoiseAroundItsTile(double metres, float expected)
        {
            Assert.AreEqual(expected, SkyRenderer.Scroll(metres, 100f), 0.0001f);
        }

        [Test]
        public void CloudsWhoseTopIsBelowTheirBaseAreReported()
        {
            SkySO sky = ScriptableObject.CreateInstance<SkySO>();
            SerializedObject serialized = new SerializedObject(sky);
            serialized.FindProperty("topAltitude").floatValue = 100f;
            LogAssert.Expect(LogType.Error, new Regex("top must be above"));

            serialized.ApplyModifiedPropertiesWithoutUndo();

            Object.DestroyImmediate(sky);
        }

        [Test]
        public void AReflectionSizeThatIsNotAPowerOfTwoIsReported()
        {
            SkySO sky = ScriptableObject.CreateInstance<SkySO>();
            SerializedObject serialized = new SerializedObject(sky);
            serialized.FindProperty("reflectionSize").intValue = 100;
            LogAssert.Expect(LogType.Error, new Regex("power of two"));

            serialized.ApplyModifiedPropertiesWithoutUndo();

            Object.DestroyImmediate(sky);
        }
    }
}
