using System.Collections.Generic;
using CatQuarium.Core.UI;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class VideoOptionsTests
    {
        private GraphicsPresetsSO _catalog;
        private VideoOptions _defaults;
        private readonly List<Vector2Int> _sizes = new List<Vector2Int> { new Vector2Int(1280, 800) };

        [SetUp]
        public void LoadPresets()
        {
            _catalog = Resources.Load<GraphicsPresetsSO>("GraphicsPresets");
            Assert.IsNotNull(_catalog);
            _defaults = new VideoOptions { quality = _catalog.Presets[0].quality, resolution = _sizes[0] };
        }

        [Test]
        public void AllFivePresetsAreValidAndDistinct()
        {
            string[] names = { "Ultra", "High", "Medium", "Low", "Steam Deck" };
            Assert.AreEqual(names.Length, _catalog.Presets.Count);
            for (int i = 0; i < names.Length; i++)
            {
                GraphicsPresetsSO.Preset preset = _catalog.Presets[i];
                Assert.AreEqual(names[i], preset.name);
                Assert.IsTrue(preset.quality.Valid);
                Assert.AreEqual(i, _catalog.Match(preset.quality, q => q));
                Assert.AreEqual(i, _catalog.Match(preset.quality, q => q.Shadows));
                Assert.AreEqual(i, _catalog.Match(preset.quality, q => q.Vegetation));
                Assert.AreEqual(i >= 3, preset.quality.cloudsDisabled);
            }
        }

        [Test]
        public void CustomQualityRoundTripsWithDisplayControls()
        {
            VideoOptions options = _defaults;
            options.quality.details = _catalog.Presets[4].quality.details;
            options.quality.cloudsDisabled = true;
            options.fps = 40;
            options.brightness = -18;
            options.contrast = 11;
            VideoOptions loaded = VideoOptions.Parse(JsonUtility.ToJson(options), _defaults, _sizes);
            Assert.AreEqual(options, loaded);
            Assert.AreEqual(-1, _catalog.Match(loaded.quality, q => q));
            Assert.AreEqual(-1, _catalog.Match(loaded.quality, q => q.Vegetation));
            Assert.IsTrue(loaded.Grading);
        }

        [Test]
        public void GroupChangesAreIndependent()
        {
            Fidelity quality = _defaults.quality;
            quality.Shadows = _catalog.Presets[3].quality.Shadows;
            Assert.AreEqual((20, 512, 1), quality.Shadows);
            Assert.AreEqual(_defaults.quality.Vegetation, quality.Vegetation);
            quality.Vegetation = _catalog.Presets[4].quality.Vegetation;
            Assert.AreEqual((60, 140), quality.Vegetation);
            Assert.AreEqual(3, _catalog.Match(quality, q => q.Shadows));
            Assert.AreEqual(4, _catalog.Match(quality, q => q.Vegetation));
            Assert.AreEqual(-1, _catalog.Match(quality, q => q));
            quality.Shadows = _defaults.quality.Shadows;
            quality.Vegetation = _defaults.quality.Vegetation;
            Assert.AreEqual(_defaults.quality, quality);
        }

        [Test]
        public void LegacyMixedSettingsKeepCloudsAndIndividualDistances()
        {
            const string json = @"{""quality"":{""scale"":100,""details"":110,""trees"":100,""shadows"":50,
                ""shadowMap"":512,""cascades"":3,""occlusion"":1,""lodBias"":1}}";
            Fidelity quality = VideoOptions.Parse(json, _defaults, _sizes).quality;
            Assert.IsFalse(quality.cloudsDisabled);
            Assert.AreEqual((50, 512, 3), quality.Shadows);
            Assert.AreEqual((110, 100), quality.Vegetation);
            Assert.AreEqual(-1, _catalog.Match(quality, q => q.Shadows));
            Assert.AreEqual(-1, _catalog.Match(quality, q => q.Vegetation));
        }

        [Test]
        public void UnsupportedDisplayValuesKeepValidQuality()
        {
            var saved = new VideoOptions
            {
                quality = _catalog.Presets[4].quality,
                resolution = new Vector2Int(4096, 2160),
                brightness = 99,
                contrast = -100,
                fps = -20
            };
            VideoOptions loaded = VideoOptions.Parse(JsonUtility.ToJson(saved), _defaults, _sizes);
            Assert.AreEqual(saved.quality, loaded.quality);
            Assert.AreEqual(_defaults.resolution, loaded.resolution);
            Assert.AreEqual(0, loaded.fps);
            Assert.AreEqual(50, loaded.brightness);
            Assert.AreEqual(-50, loaded.contrast);
        }

        [TestCase("")]
        [TestCase("bad data")]
        [TestCase("{}")]
        public void MissingOrDamagedSettingsUseDefaults(string json)
        {
            Assert.AreEqual(_defaults, VideoOptions.Parse(json, _defaults, _sizes));
        }
    }
}
