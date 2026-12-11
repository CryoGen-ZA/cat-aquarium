using System.IO;
using CatQuarium.Aquatics.Fishing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatQuarium.Editor.Items
{
    /// <summary>
    /// Makes a fish model from a picture of one seen from the side. The outline is puffed out into a body, most where
    /// the fish is deepest and hardly at all in fins and tail, and the picture is painted on both sides.
    /// </summary>
    public static class FishMeshBuilder
    {
        public const string Folder = "Assets/CatQuarium/Content/Aquatics/Fishing/Models";
        private const string ShaderName = "CatQuarium/Fish Swim";
        // Squares along the fish.
        private const int Columns = 64;
        private const int MaxRows = 128;
        private const int MaxPictureSize = 512;
        private const byte Opaque = 128;
        private const int SmoothingPasses = 600;
        // Over-relaxation, to settle in fewer passes.
        private const float Relax = 1.85f;
        // The share of the length, from the end of the tail, over which the body thins out.
        private const float TailShare = 0.4f;
        private const float TailThickness = 0.12f;

        /// <summary>
        /// Builds the mesh: one unit long along X, nose towards +X, centred on its middle.
        /// </summary>
        /// <param name="pixels">The picture, row by row from the bottom.</param>
        /// <param name="width">Its width in pixels.</param>
        /// <param name="height">Its height in pixels.</param>
        /// <param name="thickness">Width at the widest point, as a share of the length.</param>
        /// <param name="facesLeft">Whether the nose is on the left of the picture.</param>
        /// <param name="problem">Why no mesh could be made, or null.</param>
        /// <returns>The mesh, or null.</returns>
        public static Mesh Build(Color32[] pixels, int width, int height, float thickness, bool facesLeft,
            out string problem)
        {
            int left = width, right = -1, bottom = height, top = -1, solid = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[y * width + x].a < Opaque) continue;

                    solid++;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
            }

            if (solid == 0)
            {
                problem = "The picture is completely transparent.";
                return null;
            }

            if (solid == width * height)
            {
                problem = "The picture needs a transparent background around the fish.";
                return null;
            }

            float length = right - left + 1;
            float cell = length / Columns;
            int rows = Mathf.Clamp(Mathf.CeilToInt((top - bottom + 1) / cell), 1, MaxRows);
            float middle = (bottom + top + 1) * 0.5f;
            float firstRow = middle - rows * cell * 0.5f;

            bool[,] filled = new bool[Columns, rows];
            for (int y = bottom; y <= top; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    if (pixels[y * width + x].a < Opaque) continue;

                    int column = Mathf.Min((int)((x + 0.5f - left) / cell), Columns - 1);
                    int row = Mathf.Clamp((int)((y + 0.5f - firstRow) / cell), 0, rows - 1);
                    filled[column, row] = true;
                }
            }

            float[,] depth = Inflate(filled, thickness, facesLeft);

            int across = Columns + 1;
            int count = across * (rows + 1);
            // The two sides each have their own points, so that each can be lit as facing its own way.
            Vector3[] vertices = new Vector3[count * 2];
            Vector3[] normals = new Vector3[count * 2];
            Vector2[] uvs = new Vector2[count * 2];
            float step = 1f / Columns;
            for (int row = 0; row <= rows; row++)
            {
                for (int column = 0; column <= Columns; column++)
                {
                    int index = row * across + column;
                    float pixelX = left + column * cell;
                    float pixelY = firstRow + row * cell;
                    float x = (column * step - 0.5f) * (facesLeft ? -1f : 1f);
                    float y = (row - rows * 0.5f) * step;
                    float z = depth[column, row];

                    float slopeX = (At(depth, column + 1, row) - At(depth, column - 1, row)) / (2f * step);
                    float slopeY = (At(depth, column, row + 1) - At(depth, column, row - 1)) / (2f * step);
                    if (facesLeft)
                    {
                        slopeX = -slopeX;
                    }

                    vertices[index] = new Vector3(x, y, -z);
                    vertices[count + index] = new Vector3(x, y, z);
                    normals[index] = new Vector3(-slopeX, -slopeY, -1f).normalized;
                    normals[count + index] = new Vector3(-slopeX, -slopeY, 1f).normalized;
                    uvs[index] = uvs[count + index] = new Vector2(pixelX / width, pixelY / height);
                }
            }

            int cells = 0;
            foreach (bool each in filled)
            {
                cells += each ? 1 : 0;
            }

            int[] triangles = new int[cells * 12];
            int next = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    if (!filled[column, row]) continue;

                    int a = row * across + column;
                    int b = a + across;
                    // Mirroring the fish turns every triangle inside out, so the corners go round the other way.
                    int c = facesLeft ? a : a + 1;
                    int d = facesLeft ? b : b + 1;
                    int e = facesLeft ? a + 1 : a;
                    int f = facesLeft ? b + 1 : b;
                    // The side seen from -Z, then the other.
                    AddQuad(triangles, ref next, e, f, d, c);
                    AddQuad(triangles, ref next, count + c, count + d, count + f, count + e);
                }
            }

            Mesh mesh = new Mesh { vertices = vertices, normals = normals, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            problem = null;
            return mesh;
        }

        /// <summary>
        /// Makes or updates a species' model and material from its picture, and gives them to it.
        /// </summary>
        /// <returns>Why it could not be done, or null.</returns>
        public static string Generate(FishSO fish)
        {
            if (fish.SideImage == null) return "Choose a side image first.";

            Color32[] pixels = Read(fish.SideImage, out int width, out int height);
            Mesh mesh = Build(pixels, width, height, fish.Thickness, fish.FacesLeft, out string problem);
            if (mesh == null) return problem;

            Shader shader = Shader.Find(ShaderName);
            if (shader == null) return $"The shader {ShaderName} is missing.";

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder), Path.GetFileName(Folder));
            }

            // Changed in place if it is already there, so that whatever uses it carries on doing so.
            string meshPath = $"{Folder}/{fish.name}.asset";
            mesh.name = fish.name;
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (saved == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
                saved = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, saved);
                Object.DestroyImmediate(mesh);
            }

            string materialPath = $"{Folder}/{fish.name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", fish.SideImage);
            EditorUtility.SetDirty(material);

            SerializedObject serialized = new SerializedObject(fish);
            serialized.FindProperty("model").objectReferenceValue = saved;
            serialized.FindProperty("modelMaterial").objectReferenceValue = material;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return null;
        }

        // The picture's pixels at its own proportions, whatever its import settings have done to it.
        private static Color32[] Read(Texture2D picture, out int width, out int height)
        {
            width = picture.width;
            height = picture.height;
            if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(picture)) is TextureImporter importer)
            {
                importer.GetSourceTextureWidthAndHeight(out width, out height);
            }

            float shrink = Mathf.Min(1f, (float)MaxPictureSize / Mathf.Max(width, height));
            width = Mathf.Max(1, Mathf.RoundToInt(width * shrink));
            height = Mathf.Max(1, Mathf.RoundToInt(height * shrink));

            RenderTexture before = RenderTexture.active;
            RenderTexture copy = RenderTexture.GetTemporary(width, height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(picture, copy);
            RenderTexture.active = copy;
            Texture2D readable = new Texture2D(width, height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            Color32[] pixels = readable.GetPixels32();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(copy);
            Object.DestroyImmediate(readable);
            return pixels;
        }

        // How far each corner of the grid stands out from the middle: nothing around the outline, and inside it the
        // shape a soap film would take if blown up from behind.
        private static float[,] Inflate(bool[,] filled, float thickness, bool facesLeft)
        {
            int columns = filled.GetLength(0);
            int rows = filled.GetLength(1);
            bool[,] inside = new bool[columns + 1, rows + 1];
            for (int x = 1; x < columns; x++)
            {
                for (int y = 1; y < rows; y++)
                {
                    inside[x, y] = filled[x - 1, y - 1] && filled[x, y - 1] && filled[x - 1, y] && filled[x, y];
                }
            }

            float[,] film = new float[columns + 1, rows + 1];
            for (int pass = 0; pass < SmoothingPasses; pass++)
            {
                for (int x = 1; x < columns; x++)
                {
                    for (int y = 1; y < rows; y++)
                    {
                        if (!inside[x, y]) continue;

                        float level = (film[x - 1, y] + film[x + 1, y] + film[x, y - 1] + film[x, y + 1] + 4f) * 0.25f;
                        film[x, y] += (level - film[x, y]) * Relax;
                    }
                }
            }

            float highest = 0f;
            foreach (float each in film)
            {
                highest = Mathf.Max(highest, each);
            }

            float[,] depth = new float[columns + 1, rows + 1];
            if (highest <= 0f) return depth;

            for (int x = 0; x <= columns; x++)
            {
                float fromTail = (float)(facesLeft ? columns - x : x) / columns;
                // Left to itself the film would make a tail fin as fat as the body.
                float tail = Mathf.Lerp(TailThickness, 1f, Mathf.SmoothStep(0f, 1f, fromTail / TailShare));
                for (int y = 0; y <= rows; y++)
                {
                    float share = Mathf.Sqrt(Mathf.Max(0f, film[x, y]) / highest);
                    // Narrow parts, which are fins, are thinned further.
                    float fin = Mathf.SmoothStep(0f, 1f, share / 0.55f);
                    depth[x, y] = share * Mathf.Lerp(0.3f, 1f, fin) * tail * thickness * 0.5f;
                }
            }

            return depth;
        }

        private static float At(float[,] grid, int x, int y)
        {
            return grid[Mathf.Clamp(x, 0, grid.GetLength(0) - 1), Mathf.Clamp(y, 0, grid.GetLength(1) - 1)];
        }

        private static void AddQuad(int[] triangles, ref int next, int a, int b, int c, int d)
        {
            triangles[next++] = a;
            triangles[next++] = b;
            triangles[next++] = c;
            triangles[next++] = a;
            triangles[next++] = c;
            triangles[next++] = d;
        }
    }
}
