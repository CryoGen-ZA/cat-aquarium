using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Turns a substrate's heights into a mesh: its surface, and the four sides seen through the glass.
    public static class SubstrateMesh
    {
        // Metres of ground that one copy of the texture covers.
        private const float TextureSize = 0.25f;

        /// <summary>
        /// Rewrites <paramref name="mesh"/> as the top of the ground only, raised by <paramref name="lift"/>, with one
        /// texture stretched across the whole of it.
        /// </summary>
        public static void BuildSurface(SubstrateField field, Mesh mesh, float lift)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            AddTop(field, lift, vertices, uvs, triangles);
            for (int i = 0; i < uvs.Count; i++)
            {
                uvs[i] = new Vector2(vertices[i].x / field.Size.x + 0.5f, vertices[i].z / field.Size.y + 0.5f);
            }

            Fill(mesh, vertices, uvs, triangles);
        }

        /// Rewrites <paramref name="mesh"/> to match the ground.
        public static void Build(SubstrateField field, Mesh mesh)
        {
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            AddTop(field, 0f, vertices, uvs, triangles);

            int right = field.Columns - 1;
            int back = field.Rows - 1;
            // Each side runs so that it faces outwards.
            AddSide(field.Columns, i => (i, 0));
            AddSide(field.Rows, i => (right, i));
            AddSide(field.Columns, i => (right - i, back));
            AddSide(field.Rows, i => (0, back - i));

            Fill(mesh, vertices, uvs, triangles);

            void AddSide(int length, System.Func<int, (int column, int row)> at)
            {
                int start = vertices.Count;
                float along = 0f;
                Vector2 previous = default;
                for (int i = 0; i < length; i++)
                {
                    (int column, int row) = at(i);
                    Vector2 point = field.PointOf(column, row);
                    float height = field.HeightOf(column, row);
                    along += i == 0 ? 0f : Vector2.Distance(point, previous);
                    previous = point;
                    vertices.Add(new Vector3(point.x, height, point.y));
                    vertices.Add(new Vector3(point.x, 0f, point.y));
                    uvs.Add(new Vector2(along, height) / TextureSize);
                    uvs.Add(new Vector2(along, 0f) / TextureSize);
                }

                for (int i = 0; i < length - 1; i++)
                {
                    int top = start + i * 2;
                    triangles.Add(top);
                    triangles.Add(top + 2);
                    triangles.Add(top + 1);
                    triangles.Add(top + 1);
                    triangles.Add(top + 2);
                    triangles.Add(top + 3);
                }
            }
        }

        private static void AddTop(SubstrateField field, float lift, List<Vector3> vertices, List<Vector2> uvs,
            List<int> triangles)
        {
            for (int row = 0; row < field.Rows; row++)
            {
                for (int column = 0; column < field.Columns; column++)
                {
                    Vector2 point = field.PointOf(column, row);
                    vertices.Add(new Vector3(point.x, field.HeightOf(column, row) + lift, point.y));
                    uvs.Add(point / TextureSize);
                }
            }

            for (int row = 0; row < field.Rows - 1; row++)
            {
                for (int column = 0; column < field.Columns - 1; column++)
                {
                    int near = row * field.Columns + column;
                    int far = near + field.Columns;
                    triangles.Add(near);
                    triangles.Add(far);
                    triangles.Add(near + 1);
                    triangles.Add(near + 1);
                    triangles.Add(far);
                    triangles.Add(far + 1);
                }
            }
        }

        private static void Fill(Mesh mesh, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
