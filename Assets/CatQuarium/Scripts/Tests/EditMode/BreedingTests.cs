using System.Collections.Generic;
using System.Reflection;
using CatQuarium.Aquatics.Breeding;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class BreedingTests
    {
        private readonly List<Object> _assets = new List<Object>();
        private BreedingTankSO _tank;
        private BreedingSO _config;
        private FishSO _species;

        [SetUp]
        public void SetUp()
        {
            _tank = Create<BreedingTankSO>();
            SetSpace(30);
            _config = Create<BreedingSO>();
            _species = CreateSpecies(2);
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
        public void OnlyTwoOfOneSpeciesBreed()
        {
            FishCatch fish = new FishCatch(_species);
            FishCatch other = new FishCatch(CreateSpecies(2));

            Assert.AreEqual(BreedingRefusal.NeedsPair, Check(fish));
            Assert.AreEqual(BreedingRefusal.None, Check(fish, fish));
            Assert.AreEqual(BreedingRefusal.DifferentSpecies, Check(fish, other));
            Assert.AreEqual(BreedingRefusal.NeedsPair, Check(fish, fish, fish));
            Assert.IsEmpty(Breed(0.5f, fish, other));
        }

        [Test]
        public void YoungAreLimitedByTheRoomLeft()
        {
            FishCatch fish = new FishCatch(_species);

            // The highest roll asks for the biggest brood.
            Assert.AreEqual(_config.MaxBrood, Breed(0.999f, fish, fish).Count);
            Assert.AreEqual(_config.MinBrood, Breed(0f, fish, fish).Count);

            SetSpace(6);
            Assert.AreEqual(1, Breed(0.999f, fish, fish).Count);

            SetSpace(5);
            Assert.AreEqual(BreedingRefusal.NoRoom, Check(fish, fish));
            Assert.IsEmpty(Breed(0.999f, fish, fish));
        }

        [Test]
        public void QualityFallsAroundTheParentsAverage()
        {
            FishCatch poor = new FishCatch(_species, 0.2f);
            FishCatch good = new FishCatch(_species, 0.6f);

            Assert.AreEqual(0.4f - _config.QualitySwing, Breed(0f, poor, good)[0].BaseQuality, 0.001f);
            Assert.AreEqual(0.4f, Breed(0.5f, poor, good)[0].BaseQuality, 0.001f);

            FishCatch best = new FishCatch(_species, 1f);
            Assert.AreEqual(1f, Breed(0.999f, best, best)[0].BaseQuality);
        }

        [Test]
        public void RareParentsMakeRareYoungLikelier()
        {
            FishCatch plain = new FishCatch(_species);
            FishCatch rare = new FishCatch(_species, 0f, true);

            // Defaults: 5% caught, 25% with one rare parent, 50% with two.
            Assert.IsFalse(Breed(0.1f, plain, plain)[0].Mutated);
            Assert.IsTrue(Breed(0.1f, plain, rare)[0].Mutated);
            Assert.IsFalse(Breed(0.4f, plain, rare)[0].Mutated);
            Assert.IsTrue(Breed(0.4f, rare, rare)[0].Mutated);
        }

        [Test]
        public void YoungStartInOrdinaryCondition()
        {
            FishCatch neglected = new FishCatch(_species).WithConditionChange(-0.5f);

            FishCatch young = Breed(0.5f, neglected, neglected)[0];

            Assert.AreEqual(0f, young.Condition);
            Assert.AreEqual(0f, young.ConditionLost);
            Assert.AreSame(_species, young.Species);
        }

        private BreedingRefusal Check(params FishCatch[] fish)
        {
            return BreedingRules.Check(_tank, fish);
        }

        private List<FishCatch> Breed(float roll, params FishCatch[] fish)
        {
            return BreedingRules.Offspring(_tank, fish, _config, 0.05f, () => roll);
        }

        private FishSO CreateSpecies(int space)
        {
            FishSO species = Create<FishSO>();
            SetField(species, typeof(FishSO), "tankSpace", space);
            return species;
        }

        private void SetSpace(int space)
        {
            SetField(_tank, typeof(TankSO), "space", space);
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        private static void SetField(Object target, System.Type type, string name, object value)
        {
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
