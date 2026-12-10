using System.Collections.Generic;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Core.Save;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class DirtTests
    {
        [TestCase(0, DirtLevel.Clean)]
        [TestCase(9, DirtLevel.Clean)]
        [TestCase(10, DirtLevel.Dirty)]
        [TestCase(19, DirtLevel.Dirty)]
        [TestCase(20, DirtLevel.Filthy)]
        public void TheFloorGetsDirtierAsPrintsBuildUp(int total, DirtLevel level)
        {
            DirtSO config = ScriptableObject.CreateInstance<DirtSO>();

            Assert.That(config.LevelOf(total), Is.EqualTo(level));

            Object.DestroyImmediate(config);
        }

        [Test]
        public void APrintCloseToAnotherIsFound()
        {
            List<DirtSpotData> spots = new List<DirtSpotData>
            {
                new DirtSpotData { Position = Vector3.zero }, new DirtSpotData { Position = Vector3.right * 2f }
            };

            Assert.That(DirtSO.IndexNear(spots, new Vector3(1.7f, 0f, 0f), 0.5f), Is.EqualTo(1));
            Assert.That(DirtSO.IndexNear(spots, new Vector3(1f, 0f, 0f), 0.5f), Is.EqualTo(-1));
        }

        [TestCase(0.9f, 0f, true)]
        [TestCase(0f, 0.9f, false)]
        public void FurnitureCoversOnlyItsOwnFootprint(float x, float z, bool covered)
        {
            Vector3 size = new Vector3(2f, 1f, 0.6f);

            Assert.That(DirtSO.IsUnder(new Vector3(x, 0f, z), size, Vector3.zero, Quaternion.identity),
                Is.EqualTo(covered));
            // Turned a quarter, width and depth swap.
            Assert.That(DirtSO.IsUnder(new Vector3(z, 0f, x), size, Vector3.zero, Quaternion.Euler(0f, 90f, 0f)),
                Is.EqualTo(covered));
        }

        [Test]
        public void DirtSurvivesASave()
        {
            SaveData data = new SaveData();
            data.dirt.Add(new SavedDirt { position = new Vector3(1f, 2f, 3f), yaw = 45f, amount = 2 });

            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));

            Assert.That(read.dirt[0].position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(read.dirt[0].amount, Is.EqualTo(2));
        }
    }
}
