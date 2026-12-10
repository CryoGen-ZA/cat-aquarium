using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class PriceTagTests
    {
        private readonly List<FishSO> _species = new List<FishSO>();

        [TearDown]
        public void TearDown()
        {
            foreach (FishSO species in _species)
            {
                Object.DestroyImmediate(species);
            }

            _species.Clear();
        }

        [Test]
        public void EachSpeciesIsListedOnce()
        {
            FishCatch guppy = Fish("Guppy");
            List<string> lines = new List<string>();

            TankPriceTags.Describe(new[] { guppy, Fish("Goldfish"), guppy }, item => 700, 4, lines);

            Assert.That(lines, Is.EqualTo(new[] { "Guppy  7.00 Fins", "Goldfish  7.00 Fins" }));
        }

        [Test]
        public void SpeciesThatDoNotFitAreCounted()
        {
            List<string> lines = new List<string>();

            TankPriceTags.Describe(new[] { Fish("A"), Fish("B"), Fish("C"), Fish("D"), Fish("E") }, item => 105, 4,
                lines);

            Assert.That(lines, Is.EqualTo(new[] { "A  1.05 Fins", "B  1.05 Fins", "C  1.05 Fins", "+2 more" }));
        }

        private FishCatch Fish(string displayName)
        {
            FishSO species = ScriptableObject.CreateInstance<FishSO>();
            JsonUtility.FromJsonOverwrite($"{{\"displayName\":\"{displayName}\"}}", species);
            _species.Add(species);
            return new FishCatch(species);
        }
    }
}
