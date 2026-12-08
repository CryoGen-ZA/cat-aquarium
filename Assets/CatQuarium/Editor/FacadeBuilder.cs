using System.Collections.Generic;
using CatQuarium.World;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Dresses the outside of a building. Everything is placed relative to its middle, with the front towards +Z.
    internal class FacadeBuilder
    {
        private const float PitchedRoofHeight = 2f;
        private const float RoofOverhang = 0.8f;
        private const float ParapetHeight = 0.45f;
        private const float ParapetWidth = 0.2f;
        private const float GroundFloorHeight = 4.2f;
        private const float StoreyHeight = 2.8f;
        private const float WindowSpacing = 2.4f;
        private const float WindowDepth = 0.08f;

        private readonly Material _wood;
        private readonly Material _glass;
        private readonly Material _trim;
        private readonly Material _roof;
        private readonly Material _paving;
        private readonly Material[] _awnings;
        private readonly Mesh _roofMesh;

        internal FacadeBuilder(Material wood)
        {
            _wood = wood;
            _glass = CreateLitMaterial("Glass", new Color(0.65f, 0.85f, 0.95f));
            _trim = CreateLitMaterial("Trim", new Color(0.88f, 0.86f, 0.8f));
            _roof = CreateLitMaterial("Roof", new Color(0.55f, 0.22f, 0.18f));
            _paving = CreateLitMaterial("Pavement", new Color(0.62f, 0.6f, 0.57f));
            _awnings = new[]
            {
                CreateLitMaterial("AwningRed", new Color(0.7f, 0.18f, 0.15f)),
                CreateLitMaterial("AwningGreen", new Color(0.15f, 0.45f, 0.3f)),
                CreateLitMaterial("AwningBlue", new Color(0.18f, 0.3f, 0.6f))
            };
            _roofMesh = CreateRoofMesh();
        }

        internal void Dress(Transform root, TownBuilding building, int index)
        {
            Vector3 size = building.Size;
            Material awning = _awnings[index % _awnings.Length];
            // Paves the metre between the door and the street's pavement. No collider, like the pavement.
            float forecourt = building.Kind == TownBuildingKind.House ? 1.6f : size.x;
            CreateBox("Forecourt", root, _paving, new Vector3(0f, 0.025f, size.z * 0.5f + 0.5f),
                new Vector3(forecourt, 0.02f, 1.05f));
            if (building.Enterable)
            {
                // The doorway and walls are already there.
                float windowOffset = (size.x + TownBuilder.DoorWidth) * 0.25f;
                for (int side = -1; side <= 1; side += 2)
                {
                    CreateWindow(root, Vector3.forward, size.z * 0.5f, side * windowOffset, 1.5f,
                        new Vector2(1.4f, 1.2f));
                    CreateAwning(root, awning, size, side * windowOffset, 2.5f, 2.2f);
                }

                CreateFlatRoof(root, size);
                CreateNameSign(root, building, size.y - 0.8f, 1.1f);
                return;
            }

            switch (building.Kind)
            {
                case TownBuildingKind.Shop:
                    DressShop(root, building, awning);
                    break;
                case TownBuildingKind.Apartments:
                    DressApartments(root, size, awning);
                    break;
                default:
                    DressHouse(root, size);
                    break;
            }
        }

        /// A wing added to the side of a building: its forecourt, window, awning and roof.
        internal void DressWing(Transform root, Rect floor, float height, int index)
        {
            Transform wing = new GameObject("WingFront").transform;
            wing.SetParent(root, false);
            wing.localPosition = new Vector3(floor.center.x, 0f, 0f);
            float front = floor.yMax;
            CreateBox("Forecourt", wing, _paving, new Vector3(0f, 0.025f, front + 0.5f),
                new Vector3(floor.width, 0.02f, 1.05f));
            CreateWindow(wing, Vector3.forward, front, 0f, 1.5f, new Vector2(2f, 1.2f));
            CreateAwning(wing, _awnings[index % _awnings.Length], new Vector3(floor.width, height, front * 2f), 0f,
                2.5f, 2.8f);
        }

        /// A flat roof over part of a building, from its floor rectangle.
        internal void CreateRoofOver(Transform root, Rect floor, float height)
        {
            Transform roof = new GameObject("WingRoof").transform;
            roof.SetParent(root, false);
            roof.localPosition = new Vector3(floor.center.x, 0f, floor.center.y);
            CreateFlatRoof(roof, new Vector3(floor.width, height, floor.height));
        }

        private void DressShop(Transform root, TownBuilding building, Material awning)
        {
            Vector3 size = building.Size;
            float front = size.z * 0.5f;
            CreateDoor(root, front);
            float paneWidth = (size.x - 2.4f) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                CreateWindow(root, Vector3.forward, front, side * (0.9f + paneWidth * 0.5f), 1.4f,
                    new Vector2(paneWidth, 2f));
            }

            CreateAwning(root, awning, size, 0f, 2.8f, size.x * 0.92f);
            CreateNameSign(root, building, 3.55f, 0.8f);
            // A ledge between the shop and the floors above it.
            CreateBox("Ledge", root, _trim, new Vector3(0f, GroundFloorHeight, 0f),
                new Vector3(size.x + 0.2f, 0.2f, size.z + 0.2f));

            for (float y = GroundFloorHeight + 1.2f; y + 0.9f < size.y; y += StoreyHeight)
            {
                CreateWindowRow(root, Vector3.forward, front, size.x, y);
                CreateWindowRow(root, Vector3.back, front, size.x, y);
            }

            CreateFlatRoof(root, size);
        }

        private void DressApartments(Transform root, Vector3 size, Material awning)
        {
            float front = size.z * 0.5f;
            CreateDoor(root, front);
            CreateAwning(root, awning, size, 0f, 2.5f, 2.2f);
            for (float y = 1.6f; y + 0.9f < size.y; y += StoreyHeight)
            {
                // The ground floor of the front leaves the middle to the door.
                CreateWindowRow(root, Vector3.forward, front, size.x, y, y < 2f ? 1.4f : 0f);
                CreateWindowRow(root, Vector3.back, front, size.x, y);
                CreateWindowRow(root, Vector3.right, size.x * 0.5f, size.z, y);
                CreateWindowRow(root, Vector3.left, size.x * 0.5f, size.z, y);
            }

            CreateFlatRoof(root, size);
        }

        private void DressHouse(Transform root, Vector3 size)
        {
            float front = size.z * 0.5f;
            CreateDoor(root, front);
            for (int side = -1; side <= 1; side += 2)
            {
                CreateWindow(root, Vector3.forward, front, side * size.x * 0.3f, 1.5f, new Vector2(1.4f, 1.2f));
            }

            GameObject roof = new GameObject("Roof");
            roof.transform.SetParent(root, false);
            roof.transform.localPosition = new Vector3(0f, size.y, 0f);
            roof.transform.localScale = new Vector3(size.x + RoofOverhang, PitchedRoofHeight, size.z + RoofOverhang);
            roof.AddComponent<MeshFilter>().sharedMesh = _roofMesh;
            roof.AddComponent<MeshRenderer>().sharedMaterial = _roof;
        }

        private void CreateDoor(Transform root, float front)
        {
            CreateBox("Door", root, _wood, new Vector3(0f, 1.1f, front), new Vector3(1.3f, 2.2f, 0.1f));
        }

        private void CreateWindow(Transform root, Vector3 side, float distance, float along, float height, Vector2 size)
        {
            Quaternion facing = Quaternion.LookRotation(side);
            Transform window = CreateBox("Window", root, _glass,
                side * distance + facing * Vector3.right * along + Vector3.up * height,
                new Vector3(size.x, size.y, WindowDepth));
            window.localRotation = facing;
        }

        // Evenly spaced along a wall, leaving out any within the gap either side of its middle.
        private void CreateWindowRow(Transform root, Vector3 side, float distance, float width, float height,
            float gap = 0f)
        {
            int count = Mathf.Max(1, Mathf.FloorToInt(width / WindowSpacing));
            float spacing = width / count;
            for (int i = 0; i < count; i++)
            {
                float along = (i + 0.5f) * spacing - width * 0.5f;
                if (Mathf.Abs(along) < gap) continue;

                CreateWindow(root, side, distance, along, height, new Vector2(1.2f, 1.4f));
            }
        }

        // Slopes down and out from the front wall.
        private static void CreateAwning(Transform root, Material material, Vector3 size, float x, float y, float width)
        {
            Transform awning = CreateBox("Awning", root, material, new Vector3(x, y, size.z * 0.5f + 0.4f),
                new Vector3(width, 0.08f, 0.85f));
            awning.localRotation = Quaternion.Euler(18f, 0f, 0f);
        }

        // The slab doubles as the ceiling of a building that can be entered.
        private void CreateFlatRoof(Transform root, Vector3 size)
        {
            CreateBox("RoofSlab", root, _trim, new Vector3(0f, size.y + 0.05f, 0f), new Vector3(size.x, 0.1f, size.z));
            float y = size.y + ParapetHeight * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox("Parapet", root, _trim, new Vector3(0f, y, side * (size.z - ParapetWidth) * 0.5f),
                    new Vector3(size.x + 0.1f, ParapetHeight, ParapetWidth + 0.1f));
                CreateBox("Parapet", root, _trim, new Vector3(side * (size.x - ParapetWidth) * 0.5f, y, 0f),
                    new Vector3(ParapetWidth + 0.1f, ParapetHeight, size.z + 0.1f));
            }
        }

        private void CreateNameSign(Transform root, TownBuilding building, float height, float signHeight)
        {
            if (string.IsNullOrEmpty(building.SignText)) return;

            CreateSign(root, _wood, building.SignText, new Vector3(0f, height, building.Size.z * 0.5f + 0.1f),
                new Vector2(building.Size.x * 0.65f, signHeight), Vector3.forward);
        }

        // A unit-sized pitched roof with its ridge along X. Faces do not share vertices, to keep edges sharp.
        private static Mesh CreateRoofMesh()
        {
            Vector3 frontLeft = new Vector3(-0.5f, 0f, 0.5f);
            Vector3 frontRight = new Vector3(0.5f, 0f, 0.5f);
            Vector3 backLeft = new Vector3(-0.5f, 0f, -0.5f);
            Vector3 backRight = new Vector3(0.5f, 0f, -0.5f);
            Vector3 ridgeLeft = new Vector3(-0.5f, 1f, 0f);
            Vector3 ridgeRight = new Vector3(0.5f, 1f, 0f);

            List<Vector3> vertices = new List<Vector3>();
            AddTriangle(vertices, frontLeft, frontRight, ridgeRight);
            AddTriangle(vertices, frontLeft, ridgeRight, ridgeLeft);
            AddTriangle(vertices, backRight, backLeft, ridgeLeft);
            AddTriangle(vertices, backRight, ridgeLeft, ridgeRight);
            AddTriangle(vertices, backLeft, frontLeft, ridgeLeft);
            AddTriangle(vertices, frontRight, backRight, ridgeRight);
            AddTriangle(vertices, frontLeft, backLeft, backRight);
            AddTriangle(vertices, frontLeft, backRight, frontRight);

            int[] triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++)
            {
                triangles[i] = i;
            }

            Mesh mesh = new Mesh { name = "Roof", vertices = vertices.ToArray(), triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveGenerated(mesh, "RoofMesh.asset");
            return mesh;
        }

        private static void AddTriangle(List<Vector3> vertices, Vector3 a, Vector3 b, Vector3 c)
        {
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }
    }
}
