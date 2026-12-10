using System.Collections.Generic;
using System.Linq;
using CatQuarium.Editor;
using NUnit.Framework;
using UnityEngine;

namespace CatQuarium.Tests.EditMode
{
    public class RoadTests
    {
        private static readonly RoadLine[] None = new RoadLine[0];

        private static RoadLine Line(Vector3 from, Vector3 to) => new RoadLine(new[] { from, to }, 6f);

        private static RoadMesh Mesh(params RoadLine[] others)
        {
            return new RoadMesh(Line(new Vector3(-20f, 0f, 0f), new Vector3(20f, 0f, 0f)), others, _ => 0f);
        }

        [Test]
        public void TheSurfaceIsAsWideAsTheRoadAndFacesUp()
        {
            RoadMesh mesh = Mesh(None);

            mesh.AddSurface();

            List<Vector3> vertices = mesh.Surface.Vertices;
            Assert.That(vertices.Min(vertex => vertex.z), Is.EqualTo(-3f).Within(0.01f));
            Assert.That(vertices.Max(vertex => vertex.z), Is.EqualTo(3f).Within(0.01f));
            List<int> triangles = mesh.Surface.Triangles;
            Vector3 normal = Vector3.Cross(vertices[triangles[1]] - vertices[triangles[0]],
                vertices[triangles[2]] - vertices[triangles[0]]);
            Assert.That(normal.y, Is.GreaterThan(0f));
        }

        [Test]
        public void ACrossingRoadCutsThePavements()
        {
            RoadMesh mesh = Mesh(Line(new Vector3(0f, 0f, -20f), new Vector3(0f, 0f, 20f)));

            mesh.AddPavements(2f);

            Assert.That(mesh.Pavements.Vertices.Min(vertex => Mathf.Abs(vertex.x)), Is.EqualTo(3f).Within(0.15f));
        }

        [Test]
        public void ARoadEndingAtThisOneLeavesTheFarPavementWhole()
        {
            RoadMesh mesh = Mesh(Line(new Vector3(0f, 0f, 20f), Vector3.zero));

            mesh.AddPavements(2f);

            List<Vector3> vertices = mesh.Pavements.Vertices;
            Assert.That(vertices.Where(vertex => vertex.z > 0f).Min(vertex => Mathf.Abs(vertex.x)),
                Is.EqualTo(3f).Within(0.15f));
            // Whole, it runs straight past the middle.
            Assert.That(vertices.Where(vertex => vertex.z < 0f).Min(vertex => Mathf.Abs(vertex.x)), Is.LessThan(1f));
        }

        [Test]
        public void PeopleMayWalkOnTheRoadOnlyAtACrossing()
        {
            RoadMesh mesh = Mesh(None);

            mesh.AddRoadAreas(new[] { 20f });

            float half = RoadMesh.CrossingLength * 0.5f;
            Assert.IsFalse(mesh.RoadAreas.Any(area => area.From.x < half - 0.01f && area.To.x > -half + 0.01f));
            Assert.That(mesh.RoadAreas.Sum(area => Vector3.Distance(area.From, area.To)),
                Is.EqualTo(40f - RoadMesh.CrossingLength).Within(0.01f));
        }
    }
}
