using System.Collections.Generic;
using CatQuarium.Building;
using CatQuarium.Equipment;
using CatQuarium.Stock;
using CatQuarium.World;
using CatQuarium.UI;
using CatQuarium.Vehicles;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Places the town's buildings and well, and the reserve entrance gate.
    internal class TownBuilder
    {
        private const float RoofHeight = 2f;
        private const float RoofOverhang = 0.8f;
        private const int FenceSections = 4;
        private const float FenceSpacing = 2.5f;
        private const float WallThickness = 0.25f;
        private const float FloorHeight = 0.04f;
        private const float DoorWidth = 2.2f;
        private const float DoorHeight = 2.8f;
        private const float DoorClearDepth = 2f;
        // Room for the front of a bicycle, which reaches ahead of its rider.
        private const float NoRidingMargin = 1f;
        private const float InnerDoorX = 3.2f;
        private const float InnerDoorWidth = 1.8f;
        private const int DeliveryColumns = 4;
        private const int DeliveryRows = 2;
        private const float DeliverySpacing = 0.8f;
        private const int RackRods = 4;
        private const float RackSpacing = 0.35f;
        private const int CrateRackColumns = 6;
        private const float CrateSpotWidth = 0.7f;
        private const float CrateSpotDepth = 0.5f;
        private const float CrateBoardThickness = 0.05f;
        private const float CratePostWidth = 0.06f;
        private const float CrateRackMargin = 0.2f;

        private readonly TownSO _town;
        private readonly ReserveHeightmap _heightmap;
        private readonly EquipmentSO _rod;

        private Material _roof;
        private Material _wood;
        private Material _glass;
        private Material _stone;
        private Mesh _roofMesh;

        internal TownBuilder(TownSO town, ReserveHeightmap heightmap, EquipmentSO rod)
        {
            _rod = rod;
            _town = town;
            _heightmap = heightmap;
        }

        internal void Build()
        {
            _roof = CreateLitMaterial("Roof", new Color(0.55f, 0.22f, 0.18f));
            _wood = CreateLitMaterial("Wood", new Color(0.4f, 0.26f, 0.14f));
            _glass = CreateLitMaterial("Glass", new Color(0.65f, 0.85f, 0.95f));
            _stone = CreateLitMaterial("Stone", new Color(0.55f, 0.55f, 0.52f));
            _roofMesh = CreateRoofMesh();

            Transform parent = new GameObject("Town").transform;
            for (int i = 0; i < _town.Buildings.Length; i++)
            {
                CreateBuilding(parent, i, _town.Buildings[i]);
            }

            // East of the centre, leaving the path that runs west clear.
            CreateWell(parent, _town.Centre + new Vector2(5f, 0f));
            CreateGate(parent);
        }

        private Vector3 OnGround(Vector2 position)
        {
            return new Vector3(position.x, _heightmap.GroundHeight(position.x, position.y), position.y);
        }

        private void CreateBuilding(Transform parent, int index, TownBuilding building)
        {
            string name = string.IsNullOrEmpty(building.SignText) ? "House" : building.SignText;
            Transform root = new GameObject(name).transform;
            root.SetParent(parent);
            root.position = OnGround(_town.Centre + building.Offset);
            root.rotation = Quaternion.LookRotation(new Vector3(building.Facing.x, 0f, building.Facing.y));

            Vector3 size = building.Size;
            float front = size.z * 0.5f;
            Material walls = CreateLitMaterial($"Wall{index}", building.WallColour);
            if (building.Enterable)
            {
                CreateInterior(root, walls, size, building.BackroomDepth);
                CreateNoRidingZone(root, size);
            }
            else
            {
                CreateSolid("Walls", root, walls, new Vector3(0f, size.y * 0.5f, 0f), size);
                CreateBox("Door", root, _wood, new Vector3(0f, 1.1f, front), new Vector3(1.3f, 2.2f, 0.1f));
            }

            CreateRoof(root, new Vector3(0f, size.y, 0f),
                new Vector3(size.x + RoofOverhang, RoofHeight, size.z + RoofOverhang));

            float windowOffset = building.Enterable ? (size.x + DoorWidth) * 0.25f : size.x * 0.3f;
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox("Window", root, _glass, new Vector3(side * windowOffset, 1.5f, front),
                    new Vector3(1.4f, 1.2f, 0.1f));
            }

            if (!string.IsNullOrEmpty(building.SignText))
            {
                CreateSign(root, _wood, building.SignText, new Vector3(0f, size.y - 0.8f, front + 0.1f),
                    new Vector2(size.x * 0.65f, 1.1f), Vector3.forward);
            }
        }

        private static void CreateNoRidingZone(Transform root, Vector3 size)
        {
            GameObject zoneObject = new GameObject("NoRidingZone");
            zoneObject.transform.SetParent(root, false);
            SerializedObject zone = new SerializedObject(zoneObject.AddComponent<NoRidingZone>());
            zone.FindProperty("size").vector2Value =
                new Vector2(size.x, size.z) + Vector2.one * (NoRidingMargin * 2f);
            zone.ApplyModifiedPropertiesWithoutUndo();
        }

        // Outer walls with an open doorway at the front, a floor, a shop floor to build on and any backroom behind it.
        private void CreateInterior(Transform root, Material walls, Vector3 size, float backroomDepth)
        {
            float halfWidth = size.x * 0.5f;
            float halfDepth = size.z * 0.5f;
            float middle = size.y * 0.5f;
            float inset = WallThickness * 0.5f;

            CreateSolid("Floor", root, _wood, new Vector3(0f, FloorHeight * 0.5f, 0f),
                new Vector3(size.x, FloorHeight, size.z));
            CreateSolid("BackWall", root, walls, new Vector3(0f, middle, inset - halfDepth),
                new Vector3(size.x, size.y, WallThickness));
            for (int side = -1; side <= 1; side += 2)
            {
                CreateSolid("SideWall", root, walls, new Vector3(side * (halfWidth - inset), middle, 0f),
                    new Vector3(WallThickness, size.y, size.z - WallThickness * 2f));
            }

            CreateDoorWall(root, walls, size, halfDepth - inset, 0f, DoorWidth);

            // The shop floor runs from the inner face of the front wall to whatever is behind it.
            float shopFront = halfDepth - WallThickness;
            float shopBack = WallThickness - halfDepth;
            if (backroomDepth > 0f)
            {
                float partition = backroomDepth - halfDepth;
                CreateDoorWall(root, walls, size, partition, InnerDoorX, InnerDoorWidth);
                shopBack = partition + inset;
                CreateLamp(root, new Vector3(0f, size.y - 0.6f, partition - backroomDepth * 0.5f), size.x * 0.7f);
                CreateBackroom(root, size, partition - inset);
                CreateStaffOnlyVolume(root, size, partition);
            }

            CreateLamp(root, new Vector3(0f, size.y - 0.6f, (shopFront + shopBack) * 0.5f), size.x);
            CreateBuildArea(root, size.x - WallThickness * 2f, shopBack, shopFront, backroomDepth > 0f);
        }

        // Keeps townsfolk out of the backroom.
        private static void CreateStaffOnlyVolume(Transform root, Vector3 size, float partition)
        {
            GameObject volumeObject = new GameObject("StaffOnly");
            volumeObject.transform.SetParent(root, false);
            float back = -size.z * 0.5f;
            volumeObject.transform.localPosition = new Vector3(0f, 0f, (back + partition) * 0.5f);
            NavMeshModifierVolume volume = volumeObject.AddComponent<NavMeshModifierVolume>();
            volume.center = new Vector3(0f, size.y * 0.5f, 0f);
            volume.size = new Vector3(size.x, size.y, partition - back);
            volume.area = NavMesh.GetAreaFromName("Not Walkable");
        }

        // A wall across the building with a doorway in it.
        private static void CreateDoorWall(Transform root, Material walls, Vector3 size, float z, float doorX,
            float doorWidth)
        {
            float left = -size.x * 0.5f;
            float right = size.x * 0.5f;
            float doorLeft = doorX - doorWidth * 0.5f;
            float doorRight = doorX + doorWidth * 0.5f;
            CreateSolid("Wall", root, walls, new Vector3((left + doorLeft) * 0.5f, size.y * 0.5f, z),
                new Vector3(doorLeft - left, size.y, WallThickness));
            CreateSolid("Wall", root, walls, new Vector3((doorRight + right) * 0.5f, size.y * 0.5f, z),
                new Vector3(right - doorRight, size.y, WallThickness));
            CreateSolid("Lintel", root, walls, new Vector3(doorX, (DoorHeight + size.y) * 0.5f, z),
                new Vector3(doorWidth, size.y - DoorHeight, WallThickness));
        }

        private static void CreateLamp(Transform root, Vector3 position, float range)
        {
            GameObject lamp = new GameObject("Lamp");
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = position;
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.intensity = 8f;
            light.range = range;
        }

        private static void CreateBuildArea(Transform root, float width, float back, float front, bool innerDoor)
        {
            GameObject areaObject = new GameObject("BuildArea");
            areaObject.transform.SetParent(root, false);
            areaObject.transform.localPosition = new Vector3(0f, FloorHeight, (back + front) * 0.5f);
            SerializedObject area = new SerializedObject(areaObject.AddComponent<BuildArea>());
            Vector2 floor = new Vector2(width, front - back);
            area.FindProperty("floorSize").vector2Value = floor;

            SerializedProperty keepClear = area.FindProperty("keepClear");
            keepClear.arraySize = innerDoor ? 2 : 1;
            keepClear.GetArrayElementAtIndex(0).rectValue = new Rect(-(DoorWidth + 1f) * 0.5f,
                floor.y * 0.5f - DoorClearDepth, DoorWidth + 1f, DoorClearDepth);
            if (innerDoor)
            {
                keepClear.GetArrayElementAtIndex(1).rectValue = new Rect(InnerDoorX - InnerDoorWidth * 0.5f,
                    -floor.y * 0.5f, InnerDoorWidth, DoorClearDepth * 0.5f);
            }

            area.ApplyModifiedPropertiesWithoutUndo();
        }

        // Delivery spots and crate shelving on the left, and the desk with the ordering computer on the right.
        private void CreateBackroom(Transform root, Vector3 size, float front)
        {
            float back = WallThickness - size.z * 0.5f;
            float left = WallThickness - size.x * 0.5f;

            GameObject deliveryObject = new GameObject("DeliveryArea");
            deliveryObject.transform.SetParent(root, false);
            List<Object> spots = new List<Object>();
            for (int row = 0; row < DeliveryRows; row++)
            {
                for (int column = 0; column < DeliveryColumns; column++)
                {
                    Transform spot = new GameObject("Spot").transform;
                    spot.SetParent(deliveryObject.transform, false);
                    spot.localPosition = new Vector3(left + 0.5f + column * DeliverySpacing, FloorHeight,
                        back + 0.4f + row * DeliverySpacing);
                    spots.Add(spot);
                }
            }

            SetArray(deliveryObject.AddComponent<DeliveryArea>(), "spots", spots);
            CreateDesk(root, new Vector3(size.x * 0.5f - WallThickness - 1f, FloorHeight, (back + front) * 0.5f - 1f));
            CreateRodRack(root, back);
            CreateCrateRack(root, new Vector3(left + CrateRackMargin, FloorHeight, front - CrateSpotDepth * 0.5f));
        }

        // Fixed shelving for crates, against the partition. Each board is one spot; the position is its left end.
        private void CreateCrateRack(Transform root, Vector3 position)
        {
            Transform rack = new GameObject("CrateRack").transform;
            rack.SetParent(root, false);
            rack.localPosition = position;

            // Heights of the board tops, all below a cat's eyes so each can be aimed at.
            float[] levels = { 0.1f, 0.6f, 1.1f };
            for (int level = 0; level < levels.Length; level++)
            {
                for (int column = 0; column < CrateRackColumns; column++)
                {
                    Vector3 centre = new Vector3((column + 0.5f) * CrateSpotWidth,
                        levels[level] - CrateBoardThickness * 0.5f, 0f);
                    Transform board = CreateSolid($"Spot{level + 1}-{column + 1}", rack, _wood, centre,
                        new Vector3(CrateSpotWidth, CrateBoardThickness, CrateSpotDepth));
                    board.gameObject.AddComponent<ReservedSpot>();
                }
            }

            float top = levels[levels.Length - 1];
            float[] ends = { -CratePostWidth * 0.5f, CrateRackColumns * CrateSpotWidth + CratePostWidth * 0.5f };
            foreach (float x in ends)
            {
                CreateSolid("Post", rack, _wood, new Vector3(x, top * 0.5f, 0f),
                    new Vector3(CratePostWidth, top, CrateSpotDepth));
            }
        }

        // Rods stand against the back wall, between the deliveries and the desk.
        private void CreateRodRack(Transform root, float wall)
        {
            Transform rack = new GameObject("RodRack").transform;
            rack.SetParent(root, false);
            rack.localPosition = new Vector3(0f, FloorHeight, wall);
            float width = RackRods * RackSpacing;
            foreach (float height in new[] { 0.3f, 0.95f })
            {
                CreateBox("Rail", rack, _wood, new Vector3(0f, height, 0.03f), new Vector3(width, 0.08f, 0.06f));
            }

            List<Object> spots = new List<Object>();
            for (int i = 0; i < RackRods; i++)
            {
                Transform spot = new GameObject("Spot").transform;
                spot.SetParent(rack, false);
                spot.localPosition = new Vector3((i - (RackRods - 1) * 0.5f) * RackSpacing, 0.62f, 0.14f);
                spot.localEulerAngles = new Vector3(0f, 0f, 90f);
                spots.Add(spot);
            }


            EquipmentRack equipment = rack.gameObject.AddComponent<EquipmentRack>();
            Set(equipment, "item", _rod);
            SetArray(equipment, "spots", spots);
            for (int i = 0; i < RackRods; i++)
            {
                CreateRackSlot(equipment, i, ((Transform)spots[i]).localPosition);
            }
        }

        // Flat against the wall, so a racked item is always hit first and an empty position can still be aimed at.
        private static void CreateRackSlot(EquipmentRack rack, int index, Vector3 spot)
        {
            GameObject slotObject = new GameObject($"Slot{index + 1}");
            slotObject.transform.SetParent(rack.transform, false);
            slotObject.transform.localPosition = new Vector3(spot.x, spot.y, 0.03f);
            slotObject.AddComponent<BoxCollider>().size = new Vector3(RackSpacing - 0.04f, 1.1f, 0.05f);

            RackSlot slot = slotObject.AddComponent<RackSlot>();
            Set(slot, "rack", rack);
            Set(slot, "index", index);
        }

        private void CreateDesk(Transform root, Vector3 position)
        {
            Material dark = CreateLitMaterial("Computer", new Color(0.12f, 0.12f, 0.14f));
            Material screen = CreateLitMaterial("Screen", new Color(0.25f, 0.75f, 0.9f));
            Transform desk = new GameObject("OrderDesk").transform;
            desk.SetParent(root, false);
            desk.localPosition = position;
            desk.gameObject.AddComponent<OrderTerminal>();

            CreateSolid("Top", desk, _wood, new Vector3(0f, 0.78f, 0f), new Vector3(1.5f, 0.08f, 0.7f));
            for (int side = -1; side <= 1; side += 2)
            {
                CreateSolid("Leg", desk, _wood, new Vector3(side * 0.68f, 0.37f, 0f), new Vector3(0.08f, 0.74f, 0.62f));
            }

            CreateSolid("Monitor", desk, dark, new Vector3(0f, 1.12f, -0.15f), new Vector3(0.6f, 0.42f, 0.05f));
            CreateBox("Display", desk, screen, new Vector3(0f, 1.12f, -0.12f), new Vector3(0.54f, 0.36f, 0.01f));
            CreateBox("Stand", desk, dark, new Vector3(0f, 0.88f, -0.16f), new Vector3(0.08f, 0.12f, 0.06f));
            CreateBox("Keyboard", desk, dark, new Vector3(0f, 0.835f, 0.12f), new Vector3(0.42f, 0.03f, 0.16f));
        }

        private void CreateWell(Transform parent, Vector2 position)
        {
            Transform root = new GameObject("Well").transform;
            root.SetParent(parent);
            root.position = OnGround(position);

            Transform basin = CreateProp("Basin", PrimitiveType.Cylinder, root, _stone);
            basin.localPosition = new Vector3(0f, 0.5f, 0f);
            basin.localScale = new Vector3(2.6f, 0.5f, 2.6f);
            basin.gameObject.AddComponent<MeshCollider>().convex = true;

            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox("Post", root, _wood, new Vector3(side * 1.1f, 1.6f, 0f), new Vector3(0.2f, 2.2f, 0.2f));
            }

            CreateRoof(root, new Vector3(0f, 2.7f, 0f), new Vector3(3f, 0.9f, 2f));
        }

        private void CreateGate(Transform parent)
        {
            Vector2[] path = _town.PathPoints;
            int index = _town.GatePointIndex;
            Vector2 towardsTown = (path[index - 1] - path[index + 1]).normalized;
            Vector2 across = new Vector2(-towardsTown.y, towardsTown.x);
            float halfGap = _town.PathWidth * 0.5f + 0.8f;

            Transform root = new GameObject("ReserveGate").transform;
            root.SetParent(parent);
            root.position = OnGround(path[index]);
            root.rotation = Quaternion.LookRotation(new Vector3(towardsTown.x, 0f, towardsTown.y));

            for (int side = -1; side <= 1; side += 2)
            {
                CreateSolid("GatePost", root, _wood, new Vector3(side * halfGap, 1.8f, 0f),
                    new Vector3(0.4f, 5f, 0.4f));
                CreateFence(parent, path[index] + across * (side * halfGap), across * side);
            }

            float width = halfGap * 2f;
            CreateBox("Beam", root, _wood, new Vector3(0f, 4.2f, 0f), new Vector3(width + 0.8f, 0.3f, 0.45f));
            Vector2 signSize = new Vector2(width - 0.6f, 1f);
            CreateSign(root, _wood, "Nature Reserve", new Vector3(0f, 3.5f, 0.06f), signSize, Vector3.forward);
            CreateSign(root, _wood, "Nature Reserve", new Vector3(0f, 3.5f, -0.06f), signSize, Vector3.back);
        }

        // Follows the ground, so each post and rail is placed in world space.
        private void CreateFence(Transform parent, Vector2 start, Vector2 direction)
        {
            Vector3 previous = OnGround(start) + Vector3.up;
            for (int i = 1; i <= FenceSections; i++)
            {
                Vector3 top = OnGround(start + direction * (FenceSpacing * i)) + Vector3.up;
                CreateSolid("FencePost", parent, _wood, top + Vector3.down * 0.5f, new Vector3(0.2f, 1.2f, 0.2f));

                Vector3 rail = top - previous;
                Transform box = CreateSolid("FenceRail", parent, _wood, previous + rail * 0.5f,
                    new Vector3(0.1f, 0.15f, rail.magnitude));
                box.rotation = Quaternion.LookRotation(rail);
                previous = top;
            }
        }

        private void CreateRoof(Transform parent, Vector3 position, Vector3 size)
        {
            GameObject roof = new GameObject("Roof");
            roof.transform.SetParent(parent, false);
            roof.transform.localPosition = position;
            roof.transform.localScale = size;
            roof.AddComponent<MeshFilter>().sharedMesh = _roofMesh;
            roof.AddComponent<MeshRenderer>().sharedMaterial = _roof;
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
