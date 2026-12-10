using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// Where a ray meets the actual surface of a mesh, for pointing at things that have no collider. The mesh must be
    /// readable.
    /// </summary>
    public static class MeshPick
    {
        private const float Parallel = 1e-12f;

        /// <summary>
        /// The nearest point where a ray meets a mesh, from either side of its faces.
        /// </summary>
        /// <param name="mesh">The shape.</param>
        /// <param name="at">Where the shape is in the world.</param>
        /// <param name="ray">In the world.</param>
        /// <param name="distance">Along the ray to the point met.</param>
        public static bool Raycast(Mesh mesh, Transform at, Ray ray, out float distance)
        {
            // In the mesh's space. The direction is left at whatever length it comes out, so that distances stay those
            // of the world.
            Vector3 origin = at.InverseTransformPoint(ray.origin);
            Vector3 direction = at.InverseTransformVector(ray.direction);
            Vector3[] vertices = mesh.vertices;
            int[] corners = mesh.triangles;
            distance = float.MaxValue;
            for (int i = 0; i < corners.Length; i += 3)
            {
                if (Meets(origin, direction, vertices[corners[i]], vertices[corners[i + 1]], vertices[corners[i + 2]],
                        out float along) && along < distance)
                {
                    distance = along;
                }
            }

            return distance < float.MaxValue;
        }

        // The Möller-Trumbore test.
        private static bool Meets(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c, out float along)
        {
            along = 0f;
            Vector3 first = b - a;
            Vector3 second = c - a;
            Vector3 across = Vector3.Cross(direction, second);
            float determinant = Vector3.Dot(first, across);
            if (Mathf.Abs(determinant) < Parallel) return false;

            Vector3 from = origin - a;
            float u = Vector3.Dot(from, across) / determinant;
            if (u < 0f || u > 1f) return false;

            Vector3 up = Vector3.Cross(from, first);
            float v = Vector3.Dot(direction, up) / determinant;
            if (v < 0f || u + v > 1f) return false;

            along = Vector3.Dot(second, up) / determinant;
            return along > 0f;
        }
    }
}
