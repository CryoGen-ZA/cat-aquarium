using System.Collections.Generic;
using CatQuarium.Core.Save;
using CatQuarium.Aquatics.Tanks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class AquascapeTests
    {
        private static readonly Vector2 Floor = new Vector2(1.4f, 0.5f);

        private AquascapeCatalogSO _catalog;
        private SubstrateField _field;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<AquascapeCatalogSO>();
            SerializedObject catalog = new SerializedObject(_catalog);
            SerializedProperty pieces = catalog.FindProperty("pieces");
            pieces.arraySize = 2;
            // The first is a rock with one look, the second a plant with three.
            pieces.GetArrayElementAtIndex(0).FindPropertyRelative("kind").enumValueIndex =
                (int)AquaPieceKind.Hardscape;
            pieces.GetArrayElementAtIndex(1).FindPropertyRelative("kind").enumValueIndex = (int)AquaPieceKind.Plant;
            pieces.GetArrayElementAtIndex(0).FindPropertyRelative("variants").arraySize = 0;
            pieces.GetArrayElementAtIndex(1).FindPropertyRelative("variants").arraySize = 2;
            catalog.FindProperty("maxPieces").intValue = 3;
            catalog.ApplyModifiedPropertiesWithoutUndo();
            _field = _catalog.CreateField(Floor);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void PiecesAreKeptInsideTheGlassAndWithinSizeLimits()
        {
            Assert.IsTrue(Make(0, 0, new Vector2(9f, -9f), 50f, out AquaPiece piece));

            Assert.AreEqual(Floor.x * 0.5f, piece.X, 0.0001f);
            Assert.AreEqual(Floor.y * -0.5f, piece.Z, 0.0001f);
            Assert.AreEqual(_catalog.MaxPieceSize, piece.Size, 0.0001f);
        }

        [Test]
        public void AFullTankAndUnknownOrBrokenPiecesAreRefused()
        {
            Assert.IsFalse(Make(_catalog.MaxPieces, 0, Vector2.zero, 1f, out _));
            Assert.IsFalse(Make(0, -1, Vector2.zero, 1f, out _));
            Assert.IsFalse(Make(0, 2, Vector2.zero, 1f, out _));
            Assert.IsFalse(Make(0, 0, new Vector2(float.NaN, 0f), 1f, out _));
        }

        [Test]
        public void RaisingBuildsAHillThatFadesToTheRimOfTheBrush()
        {
            float level = _field.HeightAt(Vector2.zero);

            _field.Apply(SubstrateTool.Raise, Vector2.zero, 0.2f, 0.05f, 0f, 0f);

            float middle = _field.HeightAt(Vector2.zero);
            float slope = _field.HeightAt(new Vector2(0.1f, 0f));
            Assert.Greater(middle, slope);
            Assert.Greater(slope, level);
            Assert.AreEqual(level, _field.HeightAt(new Vector2(0.4f, 0f)), 0.0001f);
        }

        [Test]
        public void TheGroundStaysBetweenItsShallowestAndDeepest()
        {
            for (int i = 0; i < 100; i++)
            {
                _field.Apply(SubstrateTool.Raise, Vector2.zero, 0.2f, 0.05f, 0f, 0f);
            }

            Assert.AreEqual(_field.MaxHeight, _field.HeightAt(Vector2.zero), 0.002f);

            for (int i = 0; i < 100; i++)
            {
                _field.Apply(SubstrateTool.Lower, Vector2.zero, 0.2f, 0.05f, 0f, 0f);
            }

            Assert.Greater(_field.HeightAt(Vector2.zero), 0f);
        }

        [Test]
        public void SmoothingSoftensAPeakAndLevellingMakesATerrace()
        {
            _field.Apply(SubstrateTool.Raise, Vector2.zero, 0.1f, 0.2f, 0f, 0f);
            float peak = _field.HeightAt(Vector2.zero);

            _field.Apply(SubstrateTool.Smooth, Vector2.zero, 0.2f, 0f, 1f, 0f);

            Assert.Less(_field.HeightAt(Vector2.zero), peak);

            for (int i = 0; i < 20; i++)
            {
                _field.Apply(SubstrateTool.Level, Vector2.zero, 0.2f, 0f, 0.5f, 0.15f);
            }

            Assert.AreEqual(0.15f, _field.HeightAt(Vector2.zero), 0.003f);
            Assert.AreEqual(0.15f, _field.HeightAt(new Vector2(0.05f, 0.05f)), 0.003f);
        }

        [Test]
        public void OnlyThePointsThatMovedAreReported()
        {
            List<int> changed = new List<int>();

            _field.Apply(SubstrateTool.Raise, Vector2.zero, 0.1f, 0.05f, 0f, 0f, changed);

            Assert.IsNotEmpty(changed);
            Assert.Less(changed.Count, _field.Count / 4);
        }

        [Test]
        public void ThePointerFindsTheTopOfAHill()
        {
            _field.Apply(SubstrateTool.Raise, Vector2.zero, 0.2f, 0.15f, 0f, 0f);

            Assert.IsTrue(_field.Raycast(new Ray(new Vector3(0f, 1f, 0f), Vector3.down), out Vector3 hit));

            Assert.AreEqual(_field.HeightAt(Vector2.zero), hit.y, 0.002f);
            Assert.IsFalse(_field.Raycast(new Ray(new Vector3(2f, 1f, 0f), Vector3.down), out _));
        }

        [Test]
        public void ASculptedTankSurvivesSaving()
        {
            _field.Apply(SubstrateTool.Raise, new Vector2(0.3f, 0.1f), 0.2f, 0.1f, 0f, 0f);
            SavedAquascape saved = new SavedAquascape { substrate = "sand", heights = _field.ToArray() };
            saved.pieces.Add(new SavedPiece { item = "rock", position = new Vector2(0.2f, 0.1f), size = 1.2f });

            SavedAquascape loaded = JsonUtility.FromJson<SavedAquascape>(JsonUtility.ToJson(saved));
            SubstrateField restored = _catalog.CreateField(Floor);

            Assert.IsTrue(restored.TryLoad(loaded.heights));
            CollectionAssert.AreEqual(_field.ToArray(), restored.ToArray());
            Assert.AreEqual("sand", loaded.substrate);
            Assert.AreEqual("rock", loaded.pieces[0].item);
            Assert.AreEqual(1.2f, loaded.pieces[0].size, 0.0001f);
        }

        [Test]
        public void ADisplayTankStandsOnTheFloorAndSellsNothing()
        {
            DisplayTankSO display = ScriptableObject.CreateInstance<DisplayTankSO>();
            try
            {
                Assert.IsFalse(display.GoesInShelfSlot);
                Assert.IsFalse(display.ForSale);
            }
            finally
            {
                Object.DestroyImmediate(display);
            }
        }

        [Test]
        public void HardscapeTipsAnyWayButPlantsStayUpright()
        {
            Quaternion tipped = Quaternion.Euler(40f, 70f, 25f);

            AquaPiece.TryMake(_catalog, Floor, 0, 0, 0, Vector2.zero, tipped, 1f, out AquaPiece rock);
            AquaPiece.TryMake(_catalog, Floor, 0, 1, 0, Vector2.zero, tipped, 1f, out AquaPiece plant);

            Assert.Less(Quaternion.Angle(tipped, rock.Rotation), 0.1f);
            Assert.Less(Vector3.Angle(Vector3.up, plant.Rotation * Vector3.up), 0.1f);
            Assert.IsFalse(AquaPiece.TryMake(_catalog, Floor, 0, 0, 0, Vector2.zero, default, 1f, out _));
        }

        [Test]
        public void LooksWrapAround()
        {
            AquaPiece.TryMake(_catalog, Floor, 0, 1, 4, Vector2.zero, Quaternion.identity, 1f, out AquaPiece plant);
            AquaPiece.TryMake(_catalog, Floor, 0, 0, 4, Vector2.zero, Quaternion.identity, 1f, out AquaPiece rock);

            Assert.AreEqual(1, plant.Variant);
            Assert.AreEqual(0, rock.Variant);
        }

        [Test]
        public void AnOlderSaveKeepsItsTurnAndATippedPieceKeepsItsRotation()
        {
            SavedPiece old = JsonUtility.FromJson<SavedPiece>("{\"item\":\"rock\",\"yaw\":90.0,\"size\":1.0}");
            SavedPiece tipped = new SavedPiece { rotation = Quaternion.Euler(30f, 0f, 60f) };
            SavedPiece loaded = JsonUtility.FromJson<SavedPiece>(JsonUtility.ToJson(tipped));

            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), old.Facing()), 0.1f);
            Assert.AreEqual(0, old.variant);
            Assert.Less(Quaternion.Angle(tipped.rotation, loaded.Facing()), 0.1f);
        }

        [Test]
        public void OnlyDraggingAlongARingTurnsIt()
        {
            Assert.AreEqual(20f, Gimbal.Angle(new Vector2(10f, 0f), new Vector2(3f, 0f), 2f), 0.001f);
            Assert.AreEqual(-20f, Gimbal.Angle(new Vector2(-10f, 0f), new Vector2(3f, 0f), 2f), 0.001f);
            Assert.AreEqual(0f, Gimbal.Angle(new Vector2(0f, 10f), new Vector2(3f, 0f), 2f), 0.001f);
        }

        [Test]
        public void PaintCoversWhereTheBrushIsAndNowhereElse()
        {
            SubstrateCover cover = new SubstrateCover(_field);
            List<int> changed = new List<int>();

            cover.Paint(SubstrateTool.PaintMoss, Vector2.zero, 0.15f, 1f, changed);

            Assert.IsNotEmpty(changed);
            Assert.AreEqual(1f, cover.AmountAt(Vector2.zero, CoverKind.Moss), 0.01f);
            Assert.AreEqual(0f, cover.AmountAt(Vector2.zero, CoverKind.Grass), 0.01f);
            Assert.AreEqual(0f, cover.AmountAt(new Vector2(0.5f, 0f), CoverKind.Moss), 0.01f);
        }

        [Test]
        public void GrassPaintsOverMossAndErasingLeavesTheGroundBare()
        {
            SubstrateCover cover = new SubstrateCover(_field);
            cover.Paint(SubstrateTool.PaintMoss, Vector2.zero, 0.15f, 1f);

            cover.Paint(SubstrateTool.PaintGrass, Vector2.zero, 0.15f, 1f);
            cover.Paint(SubstrateTool.PaintGrass, Vector2.zero, 0.15f, 1f);

            Assert.AreEqual(1f, cover.AmountAt(Vector2.zero, CoverKind.Grass), 0.01f);
            Assert.AreEqual(0f, cover.AmountAt(Vector2.zero, CoverKind.Moss), 0.01f);

            cover.Paint(SubstrateTool.ErasePaint, Vector2.zero, 0.4f, 1f);

            Assert.IsTrue(cover.IsBare);
        }

        [Test]
        public void PaintSurvivesSavingAndSculptingToolsLeaveItAlone()
        {
            SubstrateCover cover = new SubstrateCover(_field);
            cover.Paint(SubstrateTool.PaintGrass, new Vector2(0.2f, 0f), 0.15f, 0.5f);
            byte[] painted = cover.ToArray();
            cover.Paint(SubstrateTool.Raise, new Vector2(0.2f, 0f), 0.15f, 1f);
            CollectionAssert.AreEqual(painted, cover.ToArray());

            SavedAquascape saved = new SavedAquascape { paint = cover.ToArray() };
            SubstrateCover restored = new SubstrateCover(_field);

            Assert.IsTrue(restored.TryLoad(JsonUtility.FromJson<SavedAquascape>(JsonUtility.ToJson(saved)).paint));
            CollectionAssert.AreEqual(painted, restored.ToArray());
            Assert.IsFalse(restored.TryLoad(JsonUtility.FromJson<SavedAquascape>("{}").paint));
        }

        [Test]
        public void AMovedPieceStaysInsideTheGlass()
        {
            Vector2 moved = AquaPiece.Inside(new Vector2(-9f, 9f), Floor);

            Assert.AreEqual(new Vector2(Floor.x * -0.5f, Floor.y * 0.5f), moved);
            Assert.AreEqual(new Vector2(0.1f, 0.1f), AquaPiece.Inside(new Vector2(0.1f, 0.1f), Floor));
        }

        [Test]
        public void ARayPassesThroughTheEmptyPartOfAShapeToWhatIsBehind()
        {
            // Two small triangles at opposite corners: a wide box around mostly nothing.
            Mesh sparse = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(-1f, -1f, 0f), new Vector3(-1f, -0.8f, 0f), new Vector3(-0.8f, -1f, 0f),
                    new Vector3(1f, 1f, 0f), new Vector3(1f, 0.8f, 0f), new Vector3(0.8f, 1f, 0f)
                },
                triangles = new[] { 0, 1, 2, 3, 4, 5 }
            };
            Mesh solid = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) },
                triangles = new[] { 0, 1, 2 }
            };
            GameObject front = new GameObject("front");
            GameObject back = new GameObject("back");
            try
            {
                back.transform.position = new Vector3(0f, 0f, 2f);
                back.transform.localScale = Vector3.one * 0.5f;
                Ray middle = new Ray(new Vector3(0f, 0f, -1f), Vector3.forward);

                Assert.IsFalse(MeshPick.Raycast(sparse, front.transform, middle, out _));
                Assert.IsTrue(MeshPick.Raycast(solid, back.transform, middle, out float distance));
                Assert.AreEqual(3f, distance, 0.001f);
                Assert.IsTrue(MeshPick.Raycast(sparse, front.transform,
                    new Ray(new Vector3(-0.95f, -0.95f, -1f), Vector3.forward), out _));
            }
            finally
            {
                Object.DestroyImmediate(front);
                Object.DestroyImmediate(back);
                Object.DestroyImmediate(sparse);
                Object.DestroyImmediate(solid);
            }
        }

        private bool Make(int count, int item, Vector2 point, float size, out AquaPiece piece)
        {
            return AquaPiece.TryMake(_catalog, Floor, count, item, 0, point, Quaternion.identity, size, out piece);
        }
    }
}
