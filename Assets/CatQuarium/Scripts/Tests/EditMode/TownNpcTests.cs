using CatQuarium.Shop.Building;
using CatQuarium.Environment.Npc;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class TownNpcTests
    {
        [TestCase(0f, 0f)]
        [TestCase(0.3f, 0.5f)]
        [TestCase(1f, 1f)]
        public void WanderPointsStayInTheCircleAtItsHeight(float angle, float reach)
        {
            Vector3 centre = new Vector3(500f, 22f, 230f);

            Vector3 point = TownNpc.PointInCircle(centre, 35f, angle, reach);

            Assert.That(Vector3.Distance(point, centre), Is.LessThanOrEqualTo(35.001f));
            Assert.That(point.y, Is.EqualTo(centre.y));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(1f, 1f)]
        public void FloorPointsStayInsideATurnedRoom(float x, float y)
        {
            GameObject room = new GameObject("Room");
            room.transform.SetPositionAndRotation(new Vector3(10f, 1f, -4f), Quaternion.Euler(0f, 180f, 0f));
            BuildArea area = room.AddComponent<BuildArea>();

            Vector3 point = area.PointAt(new Vector2(x, y));
            // Pulled in a little, as the edges themselves are within rounding of outside.
            bool inside = area.Contains(Vector3.Lerp(point, room.transform.position, 0.001f));
            Object.DestroyImmediate(room);

            Assert.That(inside, Is.True);
        }
    }
}
