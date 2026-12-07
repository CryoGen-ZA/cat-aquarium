using System.Collections.Generic;
using System.Linq;
using CatQuarium.Net;
using CatQuarium.Vehicles;
using CatQuarium.World;
using FishNet.Component.Transforming;
using FishNet.Object;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Saves the bicycle prefab and builds the stand beside the shop that hands them out.
    internal static class BicycleBuilder
    {
        private const string PrefabPath = "Assets/CatQuarium/Generated/Bicycle.prefab";
        private const int WaterLayer = 4;
        private const float WheelZ = 0.55f;
        // The suspension settles this far under the bicycle's weight, leaving its origin on the ground.
        private const float Sag = 0.044f;
        private const float PlaceSpacing = 0.9f;
        // From the shop wall to the nearest place, clear of the shop's no-riding zone.
        private const float PlaceFromWall = 1.5f;
        // How far back from the shop front the middle of a standing bicycle is.
        private const float PlaceFromFront = 1f;
        // From the middle of a standing bicycle back to the rail behind it.
        private const float RailBehind = 0.95f;

        internal static void Build(BicycleSO config, CoopSO coop, TownSO town, ReserveHeightmap heightmap)
        {
            Material frame = CreateLitMaterial("BicycleFrame", new Color(0.8f, 0.15f, 0.12f));
            Material dark = CreateLitMaterial("BicycleDark", new Color(0.06f, 0.06f, 0.07f));
            NetworkObject prefab = SaveNetworkPrefab(CreateBicycle(config, frame, dark).gameObject, PrefabPath);
            TownBuilding shop = town.Buildings.First(building => building.Enterable);
            CreateStand(prefab, coop.MaxPlayers, town.Centre, shop, heightmap);
        }

        // Beside the shop on the side facing the square, with the bicycles ready to ride out forwards.
        private static void CreateStand(NetworkObject prefab, int count, Vector2 townCentre, TownBuilding shop,
            ReserveHeightmap heightmap)
        {
            Material wood = CreateLitMaterial("BicycleStand", new Color(0.4f, 0.26f, 0.14f));
            Vector3 facing = new Vector3(shop.Facing.x, 0f, shop.Facing.y);
            Quaternion rotation = Quaternion.LookRotation(facing);
            Vector3 side = rotation * Vector3.right;
            if (Vector3.Dot(side, new Vector3(-shop.Offset.x, 0f, -shop.Offset.y)) < 0f)
            {
                side = -side;
            }

            Vector2 centre = townCentre + shop.Offset;
            Vector3 first = new Vector3(centre.x, 0f, centre.y) + side * (shop.Size.x * 0.5f + PlaceFromWall)
                + facing * (shop.Size.z * 0.5f - PlaceFromFront);
            Vector3 middle = first + side * ((count - 1) * PlaceSpacing * 0.5f);

            Transform stand = new GameObject("BicycleStand").transform;
            Vector3 rail = middle - facing * RailBehind;
            rail.y = heightmap.GroundHeight(rail.x, rail.z);
            stand.SetPositionAndRotation(rail, rotation);

            List<Object> places = new List<Object>();
            for (int i = 0; i < count; i++)
            {
                Vector3 position = first + side * (i * PlaceSpacing);
                position.y = heightmap.GroundHeight(position.x, position.z) + 0.05f;
                Transform place = new GameObject($"Place{i + 1}").transform;
                place.SetParent(stand);
                place.SetPositionAndRotation(position, rotation);
                places.Add(place);
            }

            float width = count * PlaceSpacing;
            CreateSolid("Rail", stand, wood, new Vector3(0f, 0.6f, 0f), new Vector3(width, 0.12f, 0.1f));
            for (int end = -1; end <= 1; end += 2)
            {
                CreateSolid("Post", stand, wood, new Vector3(end * width * 0.5f, 1.05f, 0f),
                    new Vector3(0.12f, 2.1f, 0.12f));
            }

            // Readable from the front and from behind; solid, so it can be aimed at over the bicycles.
            Vector2 sign = new Vector2(width - 0.12f, 0.9f);
            for (int face = -1; face <= 1; face += 2)
            {
                CreateSign(stand, wood, "Bicycles", new Vector3(0f, 1.65f, face * 0.05f), sign, Vector3.forward * face)
                    .gameObject.AddComponent<BoxCollider>();
            }

            BicycleStand component = stand.gameObject.AddComponent<BicycleStand>();
            Set(component, "bicycle", prefab);
            SetArray(component, "places", places);
        }

        private static Transform CreateBicycle(BicycleSO config, Material frame, Material dark)
        {
            GameObject root = new GameObject("Bicycle", typeof(NetworkObject));
            // Not removed along with a driver who disconnects.
            Set(root.GetComponent<NetworkObject>(), "_preventDespawnOnDisconnect", true);
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = config.Mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.675f, 0f);
            box.size = new Vector3(0.45f, 0.95f, 1.4f);
            box.excludeLayers = 1 << WaterLayer;
            Set(root.AddComponent<NetworkTransform>(), "_synchronizeScale", false);

            // Everything seen leans together.
            Transform lean = CreateChild("Lean", root.transform, Vector3.zero);
            float radius = config.WheelRadius;
            Vector3 rearHub = new Vector3(0f, radius, -WheelZ);
            Vector3 frontHub = new Vector3(0f, radius, WheelZ);
            Vector3 pedals = new Vector3(0f, 0.3f, -0.05f);
            Vector3 seat = new Vector3(0f, 0.75f, -0.22f);
            Vector3 neck = new Vector3(0f, 0.8f, 0.4f);
            Vector3 handlebar = new Vector3(0f, 1f, 0.47f);

            CreateTube(lean, frame, rearHub, pedals);
            CreateTube(lean, frame, rearHub, seat);
            CreateTube(lean, frame, pedals, seat);
            CreateTube(lean, frame, pedals, neck);
            CreateTube(lean, frame, seat, neck);
            CreateBox("Seat", lean, dark, seat + Vector3.up * 0.04f, new Vector3(0.14f, 0.06f, 0.26f));
            CreateBox("Carrier", lean, dark, new Vector3(0f, 0.7f, -0.62f), new Vector3(0.2f, 0.05f, 0.4f));
            CreateTube(lean, dark, new Vector3(0f, 0.7f, -0.62f), rearHub);
            CreateTube(lean, dark, pedals + Vector3.left * 0.16f, pedals + Vector3.right * 0.16f);

            // The motor places each wheel relative to its anchor, so the pivots sit level with the anchors.
            Vector3 drop = Vector3.down * Sag;
            Transform rearPivot = CreateChild("Rear", lean, rearHub + drop);
            Transform rearWheel = CreateWheel(rearPivot, dark, radius);
            rearWheel.localPosition = -drop;
            Transform frontPivot = CreateChild("Front", lean, frontHub + drop);
            Transform frontWheel = CreateWheel(frontPivot, dark, radius);
            frontWheel.localPosition = -drop;
            // Fork and handlebar steer but do not spin.
            Vector3 pivot = frontHub + drop;
            CreateTube(frontPivot, frame, frontHub - pivot, neck - pivot);
            CreateTube(frontPivot, frame, neck - pivot, handlebar - pivot);
            CreateTube(frontPivot, dark, handlebar - pivot + Vector3.left * 0.3f,
                handlebar - pivot + Vector3.right * 0.3f);

            Vector3 anchor = frontHub + drop;
            List<Object> wheels = new List<Object>
            {
                CreateAnchor(root.transform, "FrontAnchor", anchor, true, false, frontPivot, frontWheel),
                CreateAnchor(root.transform, "RearAnchor", Vector3.Scale(anchor, new Vector3(1f, 1f, -1f)), false, true,
                    rearPivot, rearWheel)
            };

            BicycleMotor motor = root.AddComponent<BicycleMotor>();
            Set(motor, "config", config);
            SetArray(motor, "wheels", wheels);
            Set(root.AddComponent<BikeLean>(), "leanPivot", lean);

            Bicycle bicycle = root.AddComponent<Bicycle>();
            Set(bicycle, "driverFigure", CreateSeatedCat("Driver", lean, new Vector3(0f, 0.45f, -0.22f)));
            Set(bicycle, "passengerFigure", CreateSeatedCat("Passenger", lean, new Vector3(0f, 0.5f, -0.65f)));
            return root.transform;
        }

        private static GameObject CreateSeatedCat(string name, Transform parent, Vector3 position)
        {
            GameObject cat = CreateCatFigure(name, parent);
            cat.transform.localPosition = position;
            cat.transform.localScale = Vector3.one * 0.8f;
            return cat;
        }

        private static ArcadeWheel CreateAnchor(Transform parent, string name, Vector3 position, bool steer, bool power,
            Transform pivot, Transform mesh)
        {
            ArcadeWheel wheel = CreateChild(name, parent, position).gameObject.AddComponent<ArcadeWheel>();
            Set(wheel, "steer", steer);
            Set(wheel, "power", power);
            Set(wheel, "steerPivot", pivot);
            Set(wheel, "wheelMesh", mesh);
            return wheel;
        }

        private static Transform CreateChild(string name, Transform parent, Vector3 position)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        // A ring of short tubes for the tyre, with spokes, centred on the object that spins.
        private static Transform CreateWheel(Transform parent, Material tyre, float wheelRadius)
        {
            const int segments = 16;
            const int spokes = 4;
            const float tyreThickness = 0.07f;
            Transform wheel = CreateChild("Wheel", parent, Vector3.zero);
            float radius = wheelRadius - tyreThickness * 0.5f;
            Vector3 previous = Vector3.up * radius;
            for (int i = 1; i <= segments; i++)
            {
                Vector3 next = Quaternion.Euler(i * 360f / segments, 0f, 0f) * Vector3.up * radius;
                CreateTube(wheel, tyre, previous, next, tyreThickness);
                previous = next;
            }

            for (int i = 0; i < spokes; i++)
            {
                Vector3 spoke = Quaternion.Euler(i * 180f / spokes, 0f, 0f) * Vector3.up * radius;
                CreateTube(wheel, tyre, -spoke, spoke, 0.015f);
            }

            return wheel;
        }

        private static void CreateTube(Transform parent, Material material, Vector3 from, Vector3 to,
            float thickness = 0.045f)
        {
            Transform tube = CreateProp("Tube", PrimitiveType.Cylinder, parent, material);
            tube.localPosition = (from + to) * 0.5f;
            tube.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            // A cylinder is two units tall.
            tube.localScale = new Vector3(thickness, (to - from).magnitude * 0.5f, thickness);
        }
    }
}
