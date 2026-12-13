using System.Collections.Generic;
using System.IO;
using CatQuarium.Core.Save;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class SaveTests
    {
        private string _folder;
        private SaveStore _store;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "catquarium-save-tests-" + System.Guid.NewGuid().ToString("N"));
            _store = new SaveStore(_folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        [Test]
        public void ASaveReadsBackAsItWasWritten()
        {
            SaveData data = new SaveData { day = 3, elapsed = 12.5f };
            data.placed.Add(new SavedPlaceable
            {
                item = "Shelf",
                position = new Vector3(1f, 2f, 3f),
                yaw = 90f,
                tanks = new List<SavedTank>
                {
                    new SavedTank
                    {
                        slot = 2, item = "Tank", dirt = 0.4f, fish = new List<SavedFish>
                        {
                            new SavedFish { species = "Guppy", condition = -0.25f, mutated = true }
                        }
                    }
                }
            });
            data.crates.Add(new SavedCrate { product = "Food", count = 4, held = true });
            data.crates.Add(new SavedCrate { product = string.Empty, count = 0 });

            data.prices.Add(new SavedPrice { item = "Guppy", price = 17 });

            _store.Write(1, data, false);

            Assert.That(_store.Read(1, out SaveData read), Is.EqualTo(SlotState.Used));
            Assert.That(read.placed[0].tanks[0].dirt, Is.EqualTo(0.4f));
            Assert.That(read.placed[0].tanks[0].fish[0].condition, Is.EqualTo(-0.25f));
            Assert.That(read.placed[0].tanks[0].fish[0].mutated, Is.True);
            Assert.That(read.prices[0].price, Is.EqualTo(17));
            Assert.That(read.crates, Has.Count.EqualTo(2));
            Assert.That(read.crates[1].product, Is.Empty);
            Assert.That(read.crates[1].count, Is.Zero);
            Assert.That(read.day, Is.EqualTo(3));
            Assert.That(read.elapsed, Is.EqualTo(12.5f));
            Assert.That(read.placed[0].position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(read.placed[0].tanks[0].fish[0].species, Is.EqualTo("Guppy"));
            Assert.That(read.crates[0].held, Is.True);
            Assert.That(_store.Read(2, out _), Is.EqualTo(SlotState.Empty));
        }

        [Test]
        public void BreedingTanksAreSavedAndOlderSavesHaveNone()
        {
            SaveData data = new SaveData();
            data.breeding.Add(new SavedBreedingTank
            {
                spot = 3, dirt = 0.2f, fish = new List<SavedFish> { new SavedFish { species = "Guppy" } }
            });

            _store.Write(1, data, false);

            Assert.That(_store.Read(1, out SaveData read), Is.EqualTo(SlotState.Used));
            Assert.That(read.breeding[0].spot, Is.EqualTo(3));
            Assert.That(read.breeding[0].dirt, Is.EqualTo(0.2f));
            Assert.That(read.breeding[0].fish[0].species, Is.EqualTo("Guppy"));
            Assert.That(JsonUtility.FromJson<SaveData>("{\"version\":3}").breeding, Is.Empty);
        }

        [Test]
        public void TheWorkerIsSavedAndOlderSavesHaveNone()
        {
            SaveData data = new SaveData
            {
                hiring = new SavedHiring { stage = 3, name = "Mochi", wage = 4000, startDay = 5 }
            };

            _store.Write(1, data, false);

            Assert.That(_store.Read(1, out SaveData read), Is.EqualTo(SlotState.Used));
            Assert.That(read.hiring.stage, Is.EqualTo(3));
            Assert.That(read.hiring.name, Is.EqualTo("Mochi"));
            Assert.That(read.hiring.wage, Is.EqualTo(4000));
            Assert.That(read.hiring.startDay, Is.EqualTo(5));
            Assert.That(JsonUtility.FromJson<SaveData>("{\"version\":3}").hiring.stage, Is.EqualTo(0));
        }

        [Test]
        public void ADebtAndTodaysUsageAreSaved()
        {
            _store.Write(1, new SaveData { fins = -1250, usedElectricity = 37.5f, usedWater = 12.25f }, false);

            Assert.That(_store.Read(1, out SaveData read), Is.EqualTo(SlotState.Used));
            Assert.That(read.fins, Is.EqualTo(-1250));
            Assert.That(read.usedElectricity, Is.EqualTo(37.5f));
            Assert.That(read.usedWater, Is.EqualTo(12.25f));
        }

        [Test]
        public void ReplacingASaveCanKeepTheOldOne()
        {
            _store.Write(1, new SaveData { day = 1 }, false);
            _store.Write(1, new SaveData { day = 2 }, true);
            _store.Write(1, new SaveData { day = 3 }, false);

            Assert.That(File.ReadAllText(_store.PathOf(1) + ".bak"), Does.Contain("\"day\": 1"));
            Assert.That(_store.Read(1, out SaveData read), Is.EqualTo(SlotState.Used));
            Assert.That(read.day, Is.EqualTo(3));
        }

        [TestCase("not a save")]
        [TestCase("{}")]
        [TestCase("{\"version\": 999}")]
        public void ADamagedOrNewerFileIsUnreadable(string contents)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(_store.PathOf(1), contents);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;

            Assert.That(_store.Read(1, out SaveData read), Is.EqualTo(SlotState.Unreadable));
            Assert.That(read, Is.Null);
        }

        [Test]
        public void DeletingEmptiesTheSlot()
        {
            _store.Write(2, new SaveData(), false);

            _store.Delete(2);

            Assert.That(_store.Read(2, out _), Is.EqualTo(SlotState.Empty));
        }
    }
}
