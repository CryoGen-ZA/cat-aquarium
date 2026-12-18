using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class BreezeMeshTests
    {
        private const string Folder = "Assets/CatQuarium/Content/Environment/World/Details/Effects/";

        [Test]
        public void EveryLeafOnTheDensitySliderIsNumbered()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "Breeze.asset");
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "HarbourMotes.shader");
            int leaves = (int)shader.GetPropertyRangeLimits(shader.FindPropertyIndex("_LeafDensity")).y;
            List<Vector3> corners = new List<Vector3>();
            mesh.GetUVs(0, corners);

            Assert.AreEqual(leaves * 4, corners.Count);
            for (int i = 0; i < corners.Count; i++)
            {
                Assert.AreEqual(i / 4, corners[i].z, $"Vertex {i}");
            }
        }
    }
}
