using System.Collections.Generic;
using System.Reflection;
using CatQuarium.Fishing;
using CatQuarium.Tanks;
using CatQuarium.World;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class TankRulesTests
    {
        private readonly List<Object> _assets = new List<Object>();
        private TankSO _tank;
        private TankInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            _tank = Create<TankSO>();
            SetField(_tank, "maxFishLengthCm", 9f);
            SetField(_tank, "space", 6);
            _inventory = new TankInventory(_tank);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _assets)
            {
                Object.DestroyImmediate(asset);
            }

            _assets.Clear();
        }

        [Test]
        public void FishLongerThanTheLimitIsRefused()
        {
            FishSO species = CreateSpecies(WaterType.Lake, 1);

            Assert.IsTrue(_inventory.CanAdd(new FishCatch(species, 9f)));
            Assert.AreEqual(TankRefusal.TooLong, Check(new FishCatch(species, 9.1f)));
            Assert.IsFalse(_inventory.TryAdd(new FishCatch(species, 9.1f)));
        }

        [Test]
        public void SpaceRunsOutBySpeciesNotByCount()
        {
            FishSO big = CreateSpecies(WaterType.Lake, 4);
            FishSO small = CreateSpecies(WaterType.Lake, 1);

            Assert.IsTrue(_inventory.TryAdd(new FishCatch(big, 5f)));
            Assert.AreEqual(TankRefusal.NoSpace, Check(new FishCatch(big, 5f)));
            Assert.IsTrue(_inventory.TryAdd(new FishCatch(small, 5f)));
            Assert.IsTrue(_inventory.TryAdd(new FishCatch(small, 5f)));
            Assert.AreEqual(6, TankRules.UsedSpace(_inventory.Items));
            Assert.IsFalse(_inventory.TryAdd(new FishCatch(small, 5f)));
        }

        [Test]
        public void SaltAndFreshWaterNeverShareATank()
        {
            FishCatch lake = new FishCatch(CreateSpecies(WaterType.Lake, 1), 5f);
            FishCatch river = new FishCatch(CreateSpecies(WaterType.River, 1), 5f);
            FishCatch ocean = new FishCatch(CreateSpecies(WaterType.Ocean, 1), 5f);

            _inventory.TryAdd(lake);

            Assert.IsTrue(_inventory.CanAdd(river));
            Assert.AreEqual(TankRefusal.WrongWater, Check(ocean));

            _inventory.RemoveAt(0);
            Assert.IsTrue(_inventory.TryAdd(ocean));
            Assert.AreEqual(TankRefusal.WrongWater, Check(lake));
        }

        private TankRefusal Check(FishCatch fishCatch)
        {
            return TankRules.Check(_tank, _inventory.Items, fishCatch);
        }

        private FishSO CreateSpecies(WaterType water, int space)
        {
            FishSO species = Create<FishSO>();
            SetField(species, "water", water);
            SetField(species, "tankSpace", space);
            return species;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        private static void SetField(Object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
