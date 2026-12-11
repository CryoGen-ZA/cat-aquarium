using CatQuarium.Aquatics.Fishing;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class RodMeshBuilderTests
    {
        private const int Bones = 6;
        private const float Length = 1f;

        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _mesh = RodMeshBuilder.Build(Bones, Length, 0.01f, 0.004f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void EveryBoneHasABindPose()
        {
            Assert.AreEqual(Bones, _mesh.bindposes.Length);
        }

        [Test]
        public void EachVertexIsFullyWeightedAcrossValidBones()
        {
            foreach (BoneWeight weight in _mesh.boneWeights)
            {
                Assert.AreEqual(1f, weight.weight0 + weight.weight1, 0.0001f);
                Assert.Less(weight.boneIndex0, Bones);
                Assert.Less(weight.boneIndex1, Bones);
            }
        }

        [Test]
        public void MeshSpansTheRodLength()
        {
            Assert.AreEqual(0f, _mesh.bounds.min.y, 0.0001f);
            Assert.AreEqual(Length, _mesh.bounds.max.y, 0.0001f);
        }

        [Test]
        public void TipVerticesFollowTheLastBone()
        {
            Vector3[] vertices = _mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (Mathf.Approximately(vertices[i].y, Length))
                {
                    Assert.AreEqual(Bones - 1, _mesh.boneWeights[i].boneIndex0);
                }
            }
        }
    }
}
