using CatQuarium.Editor.Water;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FlowMapCodecTests
    {
        [TestCase(0.5f, -0.25f, 0.8f)]
        [TestCase(-1f, 0f, 0f)]
        [TestCase(0f, 0.9f, 1f)]
        public void FlowAndFoamSurviveEncoding(float x, float y, float foam)
        {
            Color32 pixel = FlowMapCodec.Encode(new Vector2(x, y), foam);
            Vector2 flow = FlowMapCodec.DecodeFlow(pixel);

            Assert.That(flow.x, Is.EqualTo(x).Within(0.01f));
            Assert.That(flow.y, Is.EqualTo(y).Within(0.01f));
            Assert.That(FlowMapCodec.DecodeFoam(pixel), Is.EqualTo(foam).Within(0.005f));
            Assert.That(pixel.a, Is.EqualTo(255));
        }

        [Test]
        public void FlowFasterThanTheMaximumIsClampedKeepingItsDirection()
        {
            Vector2 flow = FlowMapCodec.DecodeFlow(FlowMapCodec.Encode(new Vector2(3f, 4f), 0f));

            Assert.That(flow.magnitude, Is.EqualTo(1f).Within(0.02f));
            Assert.That(flow.y / flow.x, Is.EqualTo(4f / 3f).Within(0.05f));
        }

        [Test]
        public void ABlankMapHasNoFlowAndNoFoam()
        {
            Color32[] map = FlowMapCodec.Blank();

            Assert.That(map.Length, Is.EqualTo(FlowMapCodec.Resolution * FlowMapCodec.Resolution));
            Assert.That(FlowMapCodec.DecodeFlow(map[12345]).magnitude, Is.LessThan(0.01f));
            Assert.That(FlowMapCodec.DecodeFoam(map[12345]), Is.EqualTo(0f));
        }

        [Test]
        public void WorldAndPixelPositionsConvertBothWays()
        {
            Vector2 world = new Vector2(201.3f, 143.7f);
            Vector2 pixel = FlowMapCodec.WorldToPixel(world);
            Vector2 center = FlowMapCodec.PixelToWorld(Mathf.RoundToInt(pixel.x), Mathf.RoundToInt(pixel.y));

            Assert.That(Vector2.Distance(center, world), Is.LessThan(FlowMapCodec.WorldSize / FlowMapCodec.Resolution));
        }
    }
}
