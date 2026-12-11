using CatQuarium.Aquatics.Tanks;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class TankCleaningTests
    {
        private const float DaySeconds = 720f;

        [Test]
        public void ATankNeedsCleaningThreeTimesADay()
        {
            TankCareSO care = ScriptableObject.CreateInstance<TankCareSO>();
            float dirt = 0f;
            int cleans = 0;
            for (float time = care.TickSeconds; time <= DaySeconds; time += care.TickSeconds)
            {
                dirt = care.DirtAfter(dirt, care.TickSeconds);
                if (!care.IsDirty(dirt)) continue;

                cleans++;
                dirt = 0f;
            }

            Assert.That(cleans, Is.EqualTo(3));
            Object.DestroyImmediate(care);
        }

        [Test]
        public void AlgaeStartsEvenlyOverTheWholePane()
        {
            AlgaeSheet sheet = new AlgaeSheet(new Vector2(1f, 0.5f));

            Assert.That(sheet.Left, Is.EqualTo(1f));
            Assert.That(Covered(sheet), Is.EqualTo(sheet.Columns * sheet.Rows));
        }

        [Test]
        public void ScrapingTakesAlgaeOffOnlyWhereTheBladeGoes()
        {
            AlgaeSheet sheet = new AlgaeSheet(new Vector2(1f, 0.5f));
            int before = Covered(sheet);

            // Along the bottom half.
            Assert.That(sheet.Scrape(new Vector2(0f, 0.125f), new Vector2(1f, 0.125f), new Vector2(0.1f, 0.25f)),
                Is.True);

            Assert.That(Covered(sheet), Is.LessThan(before).And.GreaterThan(0));
            for (int x = 0; x < sheet.Columns; x++)
            {
                Assert.That(sheet.At(x, 0), Is.Zero);
                Assert.That(sheet.At(x, sheet.Rows - 1), Is.EqualTo(1f));
            }
        }

        [Test]
        public void ScrapingTheWholePaneLeavesNothing()
        {
            AlgaeSheet sheet = new AlgaeSheet(new Vector2(1f, 0.5f));

            sheet.Scrape(new Vector2(0f, 0.25f), new Vector2(1f, 0.25f), new Vector2(0.2f, 0.5f));

            Assert.That(sheet.Left, Is.Zero);
            Assert.That(Covered(sheet), Is.Zero);
        }

        private static int Covered(AlgaeSheet sheet)
        {
            int covered = 0;
            for (int y = 0; y < sheet.Rows; y++)
            {
                for (int x = 0; x < sheet.Columns; x++)
                {
                    if (sheet.At(x, y) > 0f) covered++;
                }
            }

            return covered;
        }
    }
}
