using System.Collections.Generic;
using CatQuarium.Editor.Items;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class FishMeshBuilderTests
    {
        private const int Width = 128;
        private const int Height = 80;

        [Test]
        public void TheMeshIsOneLongAndAsThickAsAsked()
        {
            Mesh mesh = FishMeshBuilder.Build(Fish(), Width, Height, 0.2f, false, out string problem);

            Assert.IsNull(problem);
            Assert.AreEqual(1f, mesh.bounds.size.x, 0.001f);
            Assert.Greater(mesh.bounds.size.z, 0.12f);
            Assert.LessOrEqual(mesh.bounds.size.z, 0.2001f);
            Object.DestroyImmediate(mesh);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheThinTailEndsUpBehind(bool facesLeft)
        {
            Color32[] pixels = Fish();
            if (facesLeft)
            {
                Mirror(pixels);
            }

            Mesh mesh = FishMeshBuilder.Build(pixels, Width, Height, 0.2f, facesLeft, out _);

            float front = 0f;
            float back = 0f;
            foreach (Vector3 point in mesh.vertices)
            {
                if (point.x > 0f) front = Mathf.Max(front, Mathf.Abs(point.z));
                if (point.x < -0.3f) back = Mathf.Max(back, Mathf.Abs(point.z));
            }

            Assert.Greater(front, back * 2f);
            Object.DestroyImmediate(mesh);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheSurfaceIsClosedAndFacesOutwards(bool facesLeft)
        {
            Mesh mesh = FishMeshBuilder.Build(Fish(), Width, Height, 0.2f, facesLeft, out _);
            Vector3[] points = mesh.vertices;
            int[] triangles = mesh.triangles;

            // Every edge is walked as often one way as the other, and the volume inside comes out positive.
            Dictionary<(Vector3, Vector3), int> edges = new Dictionary<(Vector3, Vector3), int>();
            float volume = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                for (int side = 0; side < 3; side++)
                {
                    Vector3 from = points[triangles[i + side]];
                    Vector3 to = points[triangles[i + (side + 1) % 3]];
                    edges.TryGetValue((from, to), out int forward);
                    edges[(from, to)] = forward + 1;
                    edges.TryGetValue((to, from), out int back);
                    edges[(to, from)] = back - 1;
                }

                Vector3 a = points[triangles[i]];
                volume += Vector3.Dot(a, Vector3.Cross(points[triangles[i + 1]], points[triangles[i + 2]])) / 6f;
            }

            foreach (int balance in edges.Values)
            {
                Assert.AreEqual(0, balance);
            }

            Assert.Greater(volume, 0f);
            Object.DestroyImmediate(mesh);
        }

        [TestCase(0)]
        [TestCase(255)]
        public void APictureWithNoOutlineIsRefused(byte alpha)
        {
            Color32[] pixels = new Color32[Width * Height];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, alpha);
            }

            Assert.IsNull(FishMeshBuilder.Build(pixels, Width, Height, 0.2f, false, out string problem));
            Assert.IsNotNull(problem);
        }

        // An oval body towards the right, with a narrow stalk and a tail fin behind it.
        private static Color32[] Fish()
        {
            Color32[] pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float across = (x - 78f) / 42f;
                    float up = (y - 40f) / 25f;
                    bool body = across * across + up * up <= 1f;
                    bool stalk = x >= 24 && x < 45 && Mathf.Abs(y - 40) <= 5;
                    bool fin = x >= 8 && x < 26 && Mathf.Abs(y - 40) <= 26 - x * 0.6f;
                    pixels[y * Width + x] = new Color32(255, 128, 0, (byte)(body || stalk || fin ? 255 : 0));
                }
            }

            return pixels;
        }

        private static void Mirror(Color32[] pixels)
        {
            for (int y = 0; y < Height; y++)
            {
                System.Array.Reverse(pixels, y * Width, Width);
            }
        }
    }
}
