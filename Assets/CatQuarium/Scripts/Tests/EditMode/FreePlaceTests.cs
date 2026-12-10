using CatQuarium.Shop.Building;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FreePlaceTests
    {
        private static readonly Vector2 Shelf = new Vector2(2.6f, 0.7f);
        private static readonly Rect Doorway = new Rect(-1.5f, 2f, 3f, 2f);

        [Test]
        public void ACornerOfAnUprightFootprintIsWhereItShouldBe()
        {
            Vector2[] corners = FreePlace.Corners(new Vector2(1f, 1f), Shelf, 0f);

            Assert.That(corners, Has.Some.Matches<Vector2>(c => Vector2.Distance(c, new Vector2(2.3f, 1.35f)) < 0.001f));
            Assert.That(corners, Has.Some.Matches<Vector2>(c => Vector2.Distance(c, new Vector2(-0.3f, 0.65f)) < 0.001f));
        }

        [Test]
        public void ATurnedFootprintSwapsItsWidthAndDepth()
        {
            Vector2[] corners = FreePlace.Corners(Vector2.zero, Shelf, 90f);

            Assert.That(corners, Has.Some.Matches<Vector2>(c => Vector2.Distance(c, new Vector2(0.35f, -1.3f)) < 0.001f));
            Assert.That(corners, Has.Some.Matches<Vector2>(c => Vector2.Distance(c, new Vector2(-0.35f, 1.3f)) < 0.001f));
        }

        [Test]
        public void AFootprintOverlapsADoorwayOnlyWhenItReachesIt()
        {
            Assert.IsTrue(FreePlace.Overlaps(FreePlace.Corners(new Vector2(0f, 2.5f), Shelf, 0f), Doorway));
            Assert.IsFalse(FreePlace.Overlaps(FreePlace.Corners(new Vector2(-3.5f, 3f), Shelf, 0f), Doorway));
            // Touching along an edge is not overlapping.
            Assert.IsFalse(FreePlace.Overlaps(FreePlace.Corners(new Vector2(0f, 1.65f), Shelf, 0f), Doorway));
        }

        [Test]
        public void TurningCanBringAFootprintIntoADoorway()
        {
            Vector2 centre = new Vector2(1.8f, 1.2f);

            Assert.IsFalse(FreePlace.Overlaps(FreePlace.Corners(centre, Shelf, 0f), Doorway));
            Assert.IsTrue(FreePlace.Overlaps(FreePlace.Corners(centre, Shelf, 90f), Doorway));
        }
    }
}
