using CatQuarium.Shop.Building;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class WallPlaceTests
    {
        private static readonly Vector3 Poster = new Vector3(0.6f, 0.8f, 0.04f);
        // Far from anything in whatever scene is open.
        private static readonly Vector3 Room = new Vector3(0f, 500f, 0f);

        private BuildArea _area;
        private GameObject _wall;
        private GameObject _extra;

        [SetUp]
        public void BuildRoom()
        {
            _area = new GameObject("Room").AddComponent<BuildArea>();
            _area.transform.position = Room;
            // Its face is 3 m ahead of the middle of the room, looking back.
            _wall = Box(Room + new Vector3(0f, 1.5f, 3.1f), new Vector3(4f, 3f, 0.2f));
        }

        [TearDown]
        public void Clear()
        {
            Object.DestroyImmediate(_area.gameObject);
            Object.DestroyImmediate(_wall);
            if (_extra != null)
            {
                Object.DestroyImmediate(_extra);
            }
        }

        [Test]
        public void HangsFlatOnAPlainWall()
        {
            Assert.IsTrue(TryHang(new Vector3(0f, 1.5f, 3f), Vector3.back, out Quaternion rotation));
            Assert.Less(Vector3.Angle(rotation * Vector3.forward, Vector3.back), 0.1f);
        }

        [Test]
        public void RefusesToHangOffTheEdge()
        {
            Assert.IsFalse(TryHang(new Vector3(1.9f, 1.5f, 3f), Vector3.back, out _));
        }

        [Test]
        public void RefusesToOverlapWhatIsThere()
        {
            _extra = Box(Room + new Vector3(0.3f, 1.5f, 2.98f), new Vector3(0.6f, 0.8f, 0.04f));
            Physics.SyncTransforms();

            Assert.IsFalse(TryHang(new Vector3(0f, 1.5f, 3f), Vector3.back, out _));
        }

        [Test]
        public void RefusesAWallThatIsKeptBare()
        {
            _area.KeepBare(_wall.transform);

            Assert.IsFalse(TryHang(new Vector3(0f, 1.5f, 3f), Vector3.back, out _));
        }

        [Test]
        public void RefusesToCoverAWindow()
        {
            _extra = Box(Room + new Vector3(0.5f, 1.5f, 3.1f), new Vector3(0.5f, 0.5f, 0.05f));
            Object.DestroyImmediate(_extra.GetComponent<Collider>());
            SerializedObject area = new SerializedObject(_area);
            SerializedProperty windows = area.FindProperty("windows");
            windows.arraySize = 1;
            windows.GetArrayElementAtIndex(0).objectReferenceValue = _extra.GetComponent<Renderer>();
            area.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsFalse(TryHang(new Vector3(0f, 1.5f, 3f), Vector3.back, out _));
        }

        [Test]
        public void RefusesAFloor()
        {
            Assert.IsFalse(TryHang(new Vector3(0f, 3f, 3.1f), Vector3.up, out _));
        }

        private bool TryHang(Vector3 local, Vector3 normal, out Quaternion rotation)
        {
            return WallPlace.TryPlace(_area, Poster, Room + local, normal, out _, out rotation);
        }

        private static GameObject Box(Vector3 position, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = position;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }
    }
}
