using CatQuarium.Player.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class RadialChoiceTests
    {
        // Two slices, the first on the left.
        [TestCase(-50f, 0f, 0)]
        [TestCase(-10f, 50f, 0)]
        [TestCase(-10f, -50f, 0)]
        [TestCase(50f, 0f, 1)]
        [TestCase(10f, 50f, 1)]
        [TestCase(10f, -50f, 1)]
        [TestCase(0f, 0f, RadialChoice.None)]
        [TestCase(20f, 5f, RadialChoice.None)]
        public void ADirectionPicksTheSliceOnItsSide(float x, float y, int expected)
        {
            Assert.That(RadialChoice.Pick(new Vector2(x, y), 2, 270f, 30f), Is.EqualTo(expected));
        }

        // The tank wheel: three slices, the first at the top and the rest clockwise.
        [TestCase(0f, 50f, 0)]
        [TestCase(45f, -25f, 1)]
        [TestCase(-45f, -25f, 2)]
        public void ThreeSlicesFollowOnClockwise(float x, float y, int expected)
        {
            Assert.That(RadialChoice.Pick(new Vector2(x, y), 3, 0f, 30f), Is.EqualTo(expected));
        }
    }
}
