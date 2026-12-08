using System.Collections.Generic;
using CatQuarium.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class TownLayoutTests
    {
        [Test]
        public void TheTownInTheProjectHasNoLayoutProblems()
        {
            TownSO town = AssetDatabase.LoadAssetAtPath<TownSO>("Assets/CatQuarium/Config/Town.asset");
            List<string> problems = new List<string>();

            town.FindLayoutProblems(problems);

            Assert.That(problems, Is.Empty);
        }

        [Test]
        public void AStreetCoversItsRoadAndPavements()
        {
            TownStreet street = new TownStreet(new Vector2(2f, -10f), new Vector2(2f, 10f), 6f);

            Assert.That(street.RunsEastWest, Is.False);
            Assert.That(street.Area(3f), Is.EqualTo(Rect.MinMaxRect(-4f, -10f, 8f, 10f)));
        }
    }
}
