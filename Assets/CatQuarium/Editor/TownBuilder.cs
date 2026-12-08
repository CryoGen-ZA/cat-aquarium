using System.Collections.Generic;
using CatQuarium.Building;
using CatQuarium.Equipment;
using CatQuarium.Stock;
using CatQuarium.World;
using CatQuarium.UI;
using CatQuarium.Upgrades;
using CatQuarium.Vehicles;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Places the town's buildings and the reserve entrance gate. Streets are <see cref="StreetBuilder"/>'s.
    internal class TownBuilder
    {
        private const int FenceSections = 4;
        private const float FenceSpacing = 2.5f;
        private const float WallThickness = 0.25f;
        private const float FloorHeight = 0.04f;
        internal const float DoorWidth = 2.2f;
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
        private const int RackMops = 2;
        private const float RackSpacing = 0.35f;
        // Middle of the door from the backroom to the breeding room, measured forwards from the shop's middle.
        private const float BreedingDoorFromPartition = 1f;
        private const float BreedingDoorWidth = 1.2f;
        private const int CrateRackColumns = 6;
        private const float CrateSpotWidth = 0.7f;
        private const float CrateSpotDepth = 0.5f;
        private const float CrateBoardThickness = 0.05f;
        private const float CratePostWidth = 0.06f;
        private const float CrateRackMargin = 0.2f;

        /// NavMesh area of the shop floor, which only customers walk on.
        internal const string ShopArea = "Shop";
        internal const string DeskName = "OrderDesk";

        private readonly TownSO _town;
        private readonly ReserveHeightmap _heightmap;
        private readonly EquipmentSO _rod;
        private readonly EquipmentSO _mop;

        private Material _wood;
        private FacadeBuilder _facades;
        // Of the shop being built.
        private readonly List<UpgradeGate.Part> _gated = new List<UpgradeGate.Part>();

        internal TownBuilder(TownSO town, ReserveHeightmap heightmap, EquipmentSO rod, EquipmentSO mop)
        {
            _rod = rod;
            _mop = mop;
            _town = town;
            _heightmap = heightmap;
        }

        internal void Build()
        {
            _wood = CreateLitMaterial("Wood", new Color(0.4f, 0.26f, 0.14f));
            _facades = new FacadeBuilder(_wood);

            Transform parent = new GameObject("Town").transform;
            for (int i = 0; i < _town.Buildings.Length; i++)
            {
                CreateBuilding(parent, i, _town.Buildings[i]);
            }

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
            Material walls = CreateLitMaterial($"Wall{index}", building.WallColour);
            if (building.Enterable)
            {
                CreateShop(root, walls, building);
            }
            else
            {
                CreateSolid("Walls", root, walls, new Vector3(0f, size.y * 0.5f, 0f), size);
            }

            _facades.Dress(root, building, index);
            if (!building.Enterable)
            {
                // Only plain scenery: the shop holds things that are looked up and used.
                foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }
        }

        private static void CreateNoRidingZone(Transform root, Rect floor)
        {
            GameObject zoneObject = new GameObject("NoRidingZone");
            zoneObject.transform.SetParent(root, false);
            zoneObject.transform.localPosition = new Vector3(floor.center.x, 0f, floor.center.y);
            SerializedObject zone = new SerializedObject(zoneObject.AddComponent<NoRidingZone>());
            zone.FindProperty("size").vector2Value = floor.size + Vector2.one * (NoRidingMargin * 2f);
            zone.ApplyModifiedPropertiesWithoutUndo();
        }

        // The shop as it starts, with the rooms it can grow into built around it and shut off.
        private void CreateShop(Transform root, Material walls, TownBuilding shop)
        {
            Vector3 size = shop.Size;
            ShopPlan plan = _town.PlanFor(shop);
            _gated.Clear();
            BuildArea floor = CreateInterior(root, walls, size, shop.BackroomDepth);
            CreateExpansions(root, walls, size, shop.BackroomDepth, plan, floor);

            float halfWidth = size.x * 0.5f;
            CreateNoRidingZone(root, Rect.MinMaxRect(-halfWidth, -size.z * 0.5f, plan.FarWing.xMax, size.z * 0.5f));
            CreateNoRidingZone(root, plan.LeftWing);

            UpgradeGate gate = root.gameObject.AddComponent<UpgradeGate>();
            Set(gate, "floor", floor);
            SerializedObject serialized = new SerializedObject(gate);
            SerializedProperty parts = serialized.FindProperty("parts");
            parts.arraySize = _gated.Count;
            for (int i = 0; i < _gated.Count; i++)
            {
                SerializedProperty part = parts.GetArrayElementAtIndex(i);
                part.FindPropertyRelative("Target").objectReferenceValue = _gated[i].Target;
                part.FindPropertyRelative("Kind").intValue = (int)_gated[i].Kind;
                part.FindPropertyRelative("Level").intValue = _gated[i].Level;
                part.FindPropertyRelative("WhenOwned").boolValue = _gated[i].WhenOwned;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void CreateExpansions(Transform root, Material walls, Vector3 size, float backroomDepth, ShopPlan plan,
            BuildArea floor)
        {
            float height = size.y;
            float halfWidth = size.x * 0.5f;
            float halfDepth = size.z * 0.5f;
            float inset = WallThickness * 0.5f;
            float partition = backroomDepth - halfDepth;
            float shopBack = partition + inset;
            float shopFront = halfDepth - WallThickness;
            float backroomBack = WallThickness - halfDepth;
            float backroomFront = partition - inset;
            Rect left = plan.LeftWing;
            float rightEnd = plan.FarWing.xMax;

            // Floors.
            Rect rightBlock = Rect.MinMaxRect(halfWidth, -halfDepth, rightEnd, halfDepth);
            foreach (Rect part in new[] { left, rightBlock })
            {
                CreateSolid("Floor", root, _wood, new Vector3(part.center.x, FloorHeight * 0.5f, part.center.y),
                    new Vector3(part.width, FloorHeight, part.height));
            }

            // The outer walls.
            CreateWallAlongZ(root, walls, left.xMin + inset, partition - inset, halfDepth, height);
            CreateWallAlongX(root, walls, left.xMin, -halfWidth, partition, height);
            CreateWallAlongX(root, walls, left.xMin, -halfWidth, halfDepth - inset, height);
            CreateWallAlongZ(root, walls, rightEnd - inset, -halfDepth, halfDepth, height);
            CreateWallAlongX(root, walls, halfWidth, rightEnd, halfDepth - inset, height);
            CreateWallAlongX(root, walls, halfWidth, rightEnd, inset - halfDepth, height);
            // Between the wings and the breeding rooms.
            CreateWallAlongX(root, walls, halfWidth, rightEnd, partition, height);

            // The shop's own side walls. Their front parts come down with the wings.
            float leftSide = inset - halfWidth;
            float rightSide = halfWidth - inset;
            CreateWallAlongZ(root, walls, leftSide, backroomBack, shopBack, height);
            Barrier(CreateWallAlongZ(root, walls, leftSide, shopBack, shopFront, height),
                UpgradeKind.StoreExpansion, 1);
            Barrier(CreateWallAlongZ(root, walls, rightSide, shopBack, shopFront, height),
                UpgradeKind.StoreExpansion, 2);

            float door = partition - BreedingDoorFromPartition;
            float doorNear = door - BreedingDoorWidth * 0.5f;
            float doorFar = door + BreedingDoorWidth * 0.5f;
            CreateWallAlongZ(root, walls, rightSide, backroomBack, doorNear, height);
            CreateWallAlongZ(root, walls, rightSide, doorFar, shopBack, height);
            CreateSolid("Lintel", root, walls, new Vector3(rightSide, (DoorHeight + height) * 0.5f, door),
                new Vector3(WallThickness, height - DoorHeight, BreedingDoorWidth));
            Barrier(CreateSolid("BreedingDoor", root, _wood, new Vector3(rightSide, DoorHeight * 0.5f, door),
                new Vector3(WallThickness * 0.5f, DoorHeight, BreedingDoorWidth)), UpgradeKind.BreedingRoom, 1);

            // Between the two right wings, and between the two halves of the breeding room.
            float divide = plan.RightWing.xMax - inset;
            Barrier(CreateWallAlongZ(root, walls, divide, shopBack, shopFront, height),
                UpgradeKind.StoreExpansion, 3);
            Barrier(CreateWallAlongZ(root, walls, divide, backroomBack, backroomFront, height),
                UpgradeKind.BreedingRoom, 2);

            Rect[] wings = { left, plan.RightWing, plan.FarWing };
            for (int i = 0; i < wings.Length; i++)
            {
                _facades.DressWing(root, wings[i], height, i);
                _facades.CreateRoofOver(root, wings[i], height);
                Barrier(CreateBoards(root, wings[i]), UpgradeKind.StoreExpansion, i + 1);
                AddRoomLamp(root, wings[i], height, wings[i].width + 2f, 6f, UpgradeKind.StoreExpansion, i + 1);
                CreateAreaVolume("ShopFloorArea", root, Rect.MinMaxRect(wings[i].xMin, shopBack, wings[i].xMax,
                    halfDepth), height, ShopArea);
            }

            Rect[] breeding = { plan.Breeding, plan.BreedingExtension };
            for (int i = 0; i < breeding.Length; i++)
            {
                _facades.CreateRoofOver(root, breeding[i], height);
                AddRoomLamp(root, breeding[i], height, breeding[i].width + 1f, 4f, UpgradeKind.BreedingRoom, i + 1);
                CreateAreaVolume("StaffOnly", root, breeding[i], height, "Not Walkable");
            }

            CreateBreedingTanks(root, plan.Breeding, backroomBack, 2);
            CreateBreedingTanks(root, plan.BreedingExtension, backroomBack, 3);

            // Floor to build on, relative to the middle of the shop floor.
            float middle = (shopBack + shopFront) * 0.5f;
            Rect[] sections =
            {
                Rect.MinMaxRect(left.xMin + WallThickness, shopBack - middle, -halfWidth, shopFront - middle),
                Rect.MinMaxRect(halfWidth, shopBack - middle, plan.RightWing.xMax - WallThickness, shopFront - middle),
                Rect.MinMaxRect(plan.FarWing.xMin, shopBack - middle, rightEnd - WallThickness, shopFront - middle)
            };
            SerializedObject area = new SerializedObject(floor);
            SerializedProperty list = area.FindProperty("sections");
            list.arraySize = sections.Length;
            for (int i = 0; i < sections.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Area").rectValue = sections[i];
                list.GetArrayElementAtIndex(i).FindPropertyRelative("Level").intValue = i + 1;
            }

            area.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform CreateWallAlongX(Transform root, Material walls, float from, float to, float z,
            float height)
        {
            return CreateSolid("Wall", root, walls, new Vector3((from + to) * 0.5f, height * 0.5f, z),
                new Vector3(to - from, height, WallThickness));
        }

        private static Transform CreateWallAlongZ(Transform root, Material walls, float x, float from, float to,
            float height)
        {
            return CreateSolid("Wall", root, walls, new Vector3(x, height * 0.5f, (from + to) * 0.5f),
                new Vector3(WallThickness, height, to - from));
        }

        // In the way until bought. It cuts the navigation mesh only while there, as the mesh is baked without it.
        private void Barrier(Transform barrier, UpgradeKind kind, int level)
        {
            if (barrier.TryGetComponent(out BoxCollider _))
            {
                NavMeshObstacle obstacle = barrier.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = Vector3.one;
                obstacle.carving = true;
            }

            _gated.Add(new UpgradeGate.Part { Target = barrier.gameObject, Kind = kind, Level = level });
        }

        private void AddRoomLamp(Transform root, Rect room, float height, float range, float intensity, UpgradeKind kind,
            int level)
        {
            Transform holder = new GameObject("RoomLamp").transform;
            holder.SetParent(root, false);
            CreateLamp(holder, new Vector3(room.center.x, height - 0.6f, room.center.y), range, intensity);
            _gated.Add(new UpgradeGate.Part
            {
                Target = holder.gameObject, Kind = kind, Level = level, WhenOwned = true
            });
        }

        // Planks over an unused wing's window, with a notice.
        private Transform CreateBoards(Transform root, Rect wing)
        {
            Transform boards = new GameObject("Boards").transform;
            boards.SetParent(root, false);
            boards.localPosition = new Vector3(wing.center.x, 0f, wing.yMax);
            for (int i = 0; i < 3; i++)
            {
                CreateBox("Plank", boards, _wood, new Vector3(0f, 1.1f + i * 0.4f, 0.08f),
                    new Vector3(2.2f, 0.22f, 0.05f));
            }

            CreateSign(boards, _wood, "To Let", new Vector3(0f, 3.2f, 0.1f), new Vector2(2f, 0.6f), Vector3.forward);
            return boards;
        }

        // Stand-ins against the back wall until fish can be bred.
        private void CreateBreedingTanks(Transform root, Rect room, float wall, int count)
        {
            Material water = CreateTransparentMaterial("BreedingWater", new Color(0.35f, 0.7f, 0.9f, 0.55f), 0.8f);
            float width = Mathf.Min(1.2f, (room.width - WallThickness) / count - 0.25f);
            for (int i = 0; i < count; i++)
            {
                float x = room.xMin + (room.width - WallThickness) * (i + 0.5f) / count;
                Transform tank = new GameObject("BreedingTank").transform;
                tank.SetParent(root, false);
                tank.localPosition = new Vector3(x, FloorHeight, wall + 0.3f);
                CreateSolid("Stand", tank, _wood, new Vector3(0f, 0.3f, 0f), new Vector3(width, 0.6f, 0.5f));
                CreateSolid("Water", tank, water, new Vector3(0f, 0.85f, 0f), new Vector3(width, 0.5f, 0.5f));
            }
        }

        // Outer walls with an open doorway at the front, a floor, a shop floor to build on and any backroom behind it.
        private BuildArea CreateInterior(Transform root, Material walls, Vector3 size, float backroomDepth)
        {
            float halfDepth = size.z * 0.5f;
            float middle = size.y * 0.5f;
            float inset = WallThickness * 0.5f;

            CreateSolid("Floor", root, _wood, new Vector3(0f, FloorHeight * 0.5f, 0f),
                new Vector3(size.x, FloorHeight, size.z));
            CreateSolid("BackWall", root, walls, new Vector3(0f, middle, inset - halfDepth),
                new Vector3(size.x, size.y, WallThickness));
            CreateDoorWall(root, walls, size, halfDepth - inset, 0f, DoorWidth);

            // The shop floor runs from the inner face of the front wall to whatever is behind it.
            float shopFront = halfDepth - WallThickness;
            float partition = backroomDepth - halfDepth;
            float shopBack = partition + inset;
            CreateDoorWall(root, walls, size, partition, InnerDoorX, InnerDoorWidth);
            // Weaker than the shop's, as the backroom's walls are close enough to glare.
            CreateLamp(root, new Vector3(0f, size.y - 0.6f, partition - backroomDepth * 0.5f), size.x * 0.7f, 5f);
            CreateBackroom(root, size, partition - inset);
            // Keeps townsfolk out of the backroom.
            CreateAreaVolume("StaffOnly", root,
                Rect.MinMaxRect(-size.x * 0.5f, -halfDepth, size.x * 0.5f, partition), size.y, "Not Walkable");

            CreateLamp(root, new Vector3(0f, size.y - 0.6f, (shopFront + shopBack) * 0.5f), size.x, 8f);
            // Out to the front of the wall, so the doorway counts too.
            CreateAreaVolume("ShopFloorArea", root,
                Rect.MinMaxRect(-size.x * 0.5f, shopBack, size.x * 0.5f, halfDepth), size.y, ShopArea);
            return CreateBuildArea(root, size.x - WallThickness * 2f, shopBack, shopFront);
        }

        private static void CreateAreaVolume(string name, Transform root, Rect floor, float height, string areaName)
        {
            GameObject volumeObject = new GameObject(name);
            volumeObject.transform.SetParent(root, false);
            volumeObject.transform.localPosition = new Vector3(floor.center.x, 0f, floor.center.y);
            NavMeshModifierVolume volume = volumeObject.AddComponent<NavMeshModifierVolume>();
            volume.center = new Vector3(0f, height * 0.5f, 0f);
            volume.size = new Vector3(floor.width, height, floor.height);
            volume.area = NavMesh.GetAreaFromName(areaName);
            if (volume.area < 0)
            {
                Debug.LogError($"Add a NavMesh area called {areaName} in Window > AI > Navigation.");
            }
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

        private static void CreateLamp(Transform root, Vector3 position, float range, float intensity)
        {
            GameObject lamp = new GameObject("Lamp");
            lamp.transform.SetParent(root, false);
            lamp.transform.localPosition = position;
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.intensity = intensity;
            light.range = range;
            // Without shadows it shines through the walls onto the pavement and into the next room.
            light.shadows = LightShadows.Soft;
        }

        private static BuildArea CreateBuildArea(Transform root, float width, float back, float front)
        {
            GameObject areaObject = new GameObject("BuildArea");
            areaObject.transform.SetParent(root, false);
            areaObject.transform.localPosition = new Vector3(0f, FloorHeight, (back + front) * 0.5f);
            BuildArea built = areaObject.AddComponent<BuildArea>();
            SerializedObject area = new SerializedObject(built);
            Vector2 floor = new Vector2(width, front - back);
            area.FindProperty("floorSize").vector2Value = floor;

            SerializedProperty keepClear = area.FindProperty("keepClear");
            keepClear.arraySize = 2;
            keepClear.GetArrayElementAtIndex(0).rectValue = new Rect(-(DoorWidth + 1f) * 0.5f,
                floor.y * 0.5f - DoorClearDepth, DoorWidth + 1f, DoorClearDepth);
            keepClear.GetArrayElementAtIndex(1).rectValue = new Rect(InnerDoorX - InnerDoorWidth * 0.5f,
                -floor.y * 0.5f, InnerDoorWidth, DoorClearDepth * 0.5f);
            area.ApplyModifiedPropertiesWithoutUndo();
            return built;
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

        // Rods and mops stand against the back wall, between the deliveries and the desk.
        private void CreateRodRack(Transform root, float wall)
        {
            Transform rack = new GameObject("RodRack").transform;
            rack.SetParent(root, false);
            rack.localPosition = new Vector3(0f, FloorHeight, wall);
            const int count = RackRods + RackMops;
            float width = count * RackSpacing;
            foreach (float height in new[] { 0.3f, 0.95f })
            {
                CreateBox("Rail", rack, _wood, new Vector3(0f, height, 0.03f), new Vector3(width, 0.08f, 0.06f));
            }

            List<Object> spots = new List<Object>();
            List<Object> items = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                Transform spot = new GameObject("Spot").transform;
                spot.SetParent(rack, false);
                spot.localPosition = new Vector3((i - (count - 1) * 0.5f) * RackSpacing, 0.62f, 0.14f);
                spot.localEulerAngles = new Vector3(0f, 0f, 90f);
                spots.Add(spot);
                items.Add(i < RackRods ? _rod : _mop);
            }

            EquipmentRack equipment = rack.gameObject.AddComponent<EquipmentRack>();
            SetArray(equipment, "items", items);
            SetArray(equipment, "spots", spots);
            for (int i = 0; i < count; i++)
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

        // The furniture only; ComputerBuilder adds what makes it work.
        private void CreateDesk(Transform root, Vector3 position)
        {
            Material dark = CreateLitMaterial("Computer", new Color(0.12f, 0.12f, 0.14f));
            Transform desk = new GameObject(DeskName).transform;
            desk.SetParent(root, false);
            desk.localPosition = position;

            CreateSolid("Top", desk, _wood, new Vector3(0f, 0.78f, 0f), new Vector3(1.5f, 0.08f, 0.7f));
            for (int side = -1; side <= 1; side += 2)
            {
                CreateSolid("Leg", desk, _wood, new Vector3(side * 0.68f, 0.37f, 0f), new Vector3(0.08f, 0.74f, 0.62f));
            }

            CreateSolid("Monitor", desk, dark, new Vector3(0f, 1.12f, -0.15f), new Vector3(0.6f, 0.42f, 0.05f));
            CreateBox("Stand", desk, dark, new Vector3(0f, 0.88f, -0.16f), new Vector3(0.08f, 0.12f, 0.06f));
            CreateBox("Keyboard", desk, dark, new Vector3(0f, 0.835f, 0.12f), new Vector3(0.42f, 0.03f, 0.16f));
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
    }
}
