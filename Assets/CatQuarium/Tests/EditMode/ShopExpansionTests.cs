using CatQuarium.Building;
using CatQuarium.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class ShopExpansionTests
    {
        private BuildArea _floor;

        [SetUp]
        public void SetUp()
        {
            // The default floor is 11.5 x 9.5, with one more section to its left.
            _floor = new GameObject("Floor").AddComponent<BuildArea>();
            SerializedObject serialized = new SerializedObject(_floor);
            SerializedProperty sections = serialized.FindProperty("sections");
            sections.arraySize = 1;
            sections.GetArrayElementAtIndex(0).FindPropertyRelative("Area").rectValue =
                new Rect(-12f, -4f, 6f, 8f);
            sections.GetArrayElementAtIndex(0).FindPropertyRelative("Level").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_floor.gameObject);
        }

        [Test]
        public void ASectionCanBeBuiltOnOnlyOnceOpen()
        {
            Vector3 wanted = new Vector3(-9f, 0f, 0f);
            Assert.IsFalse(_floor.Contains(wanted));

            _floor.OpenLevel = 1;

            Assert.IsTrue(_floor.Contains(wanted));
            Assert.IsTrue(_floor.TrySnap(wanted, Vector3.one, 0, out Vector3 position, out _));
            Assert.That(Vector3.Distance(position, wanted), Is.LessThan(0.5f));
        }

        [Test]
        public void PointsSpreadOverWhatIsOpen()
        {
            Assert.That(_floor.PointAt(new Vector2(1f, 0.5f)).x, Is.EqualTo(5.75f).Within(0.01f));

            _floor.OpenLevel = 1;

            Assert.IsTrue(_floor.Contains(_floor.PointAt(new Vector2(0.99f, 0.5f))));
            Assert.That(_floor.PointAt(new Vector2(0.99f, 0.5f)).x, Is.LessThan(-6f));
        }

        [Test]
        public void TheRoomsStandBesideTheShopWithoutOverlapping()
        {
            Vector3 size = new Vector3(12f, 4.5f, 14f);
            ShopPlan plan = new ShopPlan(size, 4f, 6f, 4.5f);
            Rect shop = new Rect(-6f, -7f, 12f, 14f);
            Rect[] rooms = { plan.LeftWing, plan.RightWing, plan.FarWing, plan.Breeding, plan.BreedingExtension };

            for (int i = 0; i < rooms.Length; i++)
            {
                Assert.IsFalse(rooms[i].Overlaps(shop), $"room {i} and the shop");
                for (int other = i + 1; other < rooms.Length; other++)
                {
                    Assert.IsFalse(rooms[i].Overlaps(rooms[other]), $"rooms {i} and {other}");
                }
            }
        }
    }
}
