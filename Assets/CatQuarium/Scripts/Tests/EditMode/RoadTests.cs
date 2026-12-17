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
        public void KerbTrimFollowsOnlyTheRoadEdgesAndStopsAtJunctions()
        {
            RoadMesh mesh = Mesh(Line(new Vector3(0f, 0f, -20f), new Vector3(0f, 0f, 20f)));
            mesh.AddPavements(2f);

            List<Vector3> caps = mesh.KerbTrim.Vertices;
            Assert.That(caps.All(v => Mathf.Abs(v.x) >= 2.999f));
            Assert.That(caps.All(v => Mathf.Abs(v.z) >= 2.98f && Mathf.Abs(v.z) <= 3.2f));
            foreach (int side in new[] { -1, 1 })
            {
                Assert.That(caps.Any(v => side * v.z > 3.1f && v.y > RoadMesh.DefaultPavementHeight));
                Assert.That(caps.Any(v => side * v.z > 0f && v.y < 0.01f));
            }
        }

        [Test]
        public void NoKerbTrimWithoutPavement()
        {
            RoadMesh mesh = Mesh(None);
            mesh.AddPavements(0f);
            Assert.That(mesh.KerbTrim.Vertices, Is.Empty);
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
        public void PavementsStandAtTheGivenHeightWithSidesDownToTheGround()
        {
            RoadMesh mesh = Mesh(None);

            mesh.AddPavements(2f, 0.2f);

            Assert.That(mesh.Pavements.Vertices.All(vertex => Mathf.Abs(vertex.y - 0.2f) < 0.001f));
            Assert.That(mesh.Kerbs.Vertices.Min(vertex => vertex.y), Is.EqualTo(0f).Within(0.001f));
            Assert.That(mesh.Kerbs.Vertices.Max(vertex => vertex.y), Is.EqualTo(0.2f).Within(0.001f));
            // Along the road's side, the kerb faces the road, and on the far side it faces away.
            List<Vector3> v = mesh.Kerbs.Vertices;
            for (int i = 0; i + 2 < v.Count; i += 3)
            {
                Vector3 normal = Vector3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]).normalized;
                Assert.That(Mathf.Abs(normal.y), Is.LessThan(0.001f));
                float z = (v[i].z + v[i + 1].z + v[i + 2].z) / 3f;
                if (Mathf.Abs(normal.z) > 0.5f && Mathf.Abs(Mathf.Abs(z) - 3f) < 0.01f)
                {
                    Assert.That(normal.z * Mathf.Sign(z), Is.LessThan(0f), "Kerb beside the road faces the road.");
                }
                else if (Mathf.Abs(normal.z) > 0.5f && Mathf.Abs(Mathf.Abs(z) - 5f) < 0.01f)
                {
                    Assert.That(normal.z * Mathf.Sign(z), Is.GreaterThan(0f), "Outer kerb faces away.");
                }
            }
        }

        [Test]
        public void ARoadEndsSquareEvenWhenItIsMadeOfManyPieces()
        {
            RoadLine road = new RoadLine(
                new[] { new Vector3(0f, 0f, 14f), new Vector3(0f, 0f, 7f), new Vector3(0f, 0f, 0f) }, 6f);

            Assert.That(road.Clearance(new Vector3(0f, 0f, -0.5f)), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(road.Clearance(new Vector3(2f, 0f, -1f)), Is.GreaterThan(0.9f));
            Assert.That(road.Clearance(new Vector3(0f, 0f, 15f)), Is.EqualTo(1f).Within(0.01f));
            Assert.That(road.Clearance(new Vector3(2f, 0f, 3f)), Is.LessThan(0f));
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
