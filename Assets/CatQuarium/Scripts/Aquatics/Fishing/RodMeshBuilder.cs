using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// Builds a tapered rod mesh skinned to a chain of bones stacked along +Y from the origin.
    public static class RodMeshBuilder
    {
        private const int RingsPerBone = 3;

        /// <summary>
        /// Builds the mesh. Bone <c>i</c> sits at <c>(0, i * length / boneCount, 0)</c> with no rotation, and the
        /// bind poses assume that layout under a root at the origin.
        /// </summary>
        /// <param name="boneCount">Number of bones along the rod.</param>
        /// <param name="length">Rod length.</param>
        /// <param name="baseRadius">Radius at the handle.</param>
        /// <param name="tipRadius">Radius at the tip.</param>
        /// <param name="sides">Number of sides around the rod.</param>
        public static Mesh Build(int boneCount, float length, float baseRadius, float tipRadius, int sides = 8)
        {
            int rings = boneCount * RingsPerBone + 1;
            Vector3[] vertices = new Vector3[rings * sides + 2];
            BoneWeight[] weights = new BoneWeight[vertices.Length];
            float boneLength = length / boneCount;

            for (int ring = 0; ring < rings; ring++)
            {
                float along = (float)ring / (rings - 1);
                float y = along * length;
                float radius = Mathf.Lerp(baseRadius, tipRadius, along);
                BoneWeight weight = WeightAt(y / boneLength, boneCount);
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2f / sides;
                    int index = ring * sides + side;
                    vertices[index] = new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
                    weights[index] = weight;
                }
            }

            int baseCentre = rings * sides;
            int tipCentre = baseCentre + 1;
            vertices[baseCentre] = Vector3.zero;
            vertices[tipCentre] = new Vector3(0f, length, 0f);
            weights[baseCentre] = WeightAt(0f, boneCount);
            weights[tipCentre] = WeightAt(boneCount, boneCount);

            int[] triangles = new int[((rings - 1) * sides * 2 + sides * 2) * 3];
            int next = 0;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = ring * sides + side;
                    int b = ring * sides + (side + 1) % sides;
                    int c = a + sides;
                    int d = b + sides;
                    next = AddTriangle(triangles, next, a, c, b);
                    next = AddTriangle(triangles, next, b, c, d);
                }
            }

            int lastRing = (rings - 1) * sides;
            for (int side = 0; side < sides; side++)
            {
                int nextSide = (side + 1) % sides;
                next = AddTriangle(triangles, next, baseCentre, side, nextSide);
                next = AddTriangle(triangles, next, tipCentre, lastRing + nextSide, lastRing + side);
            }

            Matrix4x4[] bindPoses = new Matrix4x4[boneCount];
            for (int bone = 0; bone < boneCount; bone++)
            {
                bindPoses[bone] = Matrix4x4.Translate(new Vector3(0f, -bone * boneLength, 0f));
            }

            Mesh mesh = new Mesh { name = "FishingRod" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.boneWeights = weights;
            mesh.bindposes = bindPoses;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // A point between two bones follows both, so the surface bends smoothly rather than creasing at a joint.
        private static BoneWeight WeightAt(float boneCoordinate, int boneCount)
        {
            float clamped = Mathf.Clamp(boneCoordinate, 0f, boneCount - 1f);
            int lower = Mathf.Min((int)clamped, boneCount - 1);
            int upper = Mathf.Min(lower + 1, boneCount - 1);
            float blend = clamped - lower;
            return new BoneWeight
            {
                boneIndex0 = lower,
                weight0 = 1f - blend,
                boneIndex1 = upper,
                weight1 = upper == lower ? 0f : blend
            };
        }

        private static int AddTriangle(int[] triangles, int at, int a, int b, int c)
        {
            triangles[at] = a;
            triangles[at + 1] = b;
            triangles[at + 2] = c;
            return at + 3;
        }
    }
}
