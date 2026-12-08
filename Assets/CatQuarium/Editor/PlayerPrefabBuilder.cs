using CatQuarium.Audio;
using CatQuarium.Building;
using CatQuarium.Cleaning;
using CatQuarium.Equipment;
using CatQuarium.Fishing;
using CatQuarium.Player;
using CatQuarium.Stock;
using CatQuarium.Upgrades;
using CatQuarium.Vehicles;
using FishNet.Component.Transforming;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Builds the networked player prefab.
    internal class PlayerPrefabBuilder
    {
        private const string PrefabPath = Root + "/Generated/Player.prefab";
        private const int DefaultLayer = 0;
        private const int IgnoreRaycastLayer = 2;
        private const int WaterLayer = 4;
        private const string MusicFolder = Root + "/Config/Music";
        private const string MusicClipPath = Root + "/Content/Audio/Music/GameLoopMusic.wav";

        private readonly PlayerMovementSO _movement;
        private readonly FishingSO _fishing;
        private readonly BuildCatalogSO _catalog;
        private readonly ProductCatalogSO _products;
        private readonly EquipmentCatalogSO _equipment;
        private readonly EquipmentSO _rod;
        private readonly EquipmentSO _mop;
        private readonly UpgradeCatalogSO _upgradeCatalog;
        private PlayerUpgrades _upgrades;

        internal PlayerPrefabBuilder(PlayerMovementSO movement, FishingSO fishing, BuildCatalogSO catalog,
            ProductCatalogSO products, EquipmentCatalogSO equipment, EquipmentSO rod, EquipmentSO mop,
            UpgradeCatalogSO upgrades)
        {
            _upgradeCatalog = upgrades;
            _equipment = equipment;
            _rod = rod;
            _mop = mop;
            _products = products;
            _movement = movement;
            _fishing = fishing;
            _catalog = catalog;
        }

        // The asset is only filled in when first made, so that later tuning is kept.
        private static MusicSO LoadOrCreateMusic()
        {
            EnsureFolder(MusicFolder);
            string path = MusicFolder + "/GameLoop.asset";
            MusicSO music = AssetDatabase.LoadAssetAtPath<MusicSO>(path);
            if (music != null) return music;

            // Streamed, so that minutes of audio are not held decompressed in memory.
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(MusicClipPath);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();

            music = ScriptableObject.CreateInstance<MusicSO>();
            SerializedObject serialized = new SerializedObject(music);
            serialized.FindProperty("clip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(MusicClipPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(music, path);
            return music;
        }

        internal NetworkObject Build()
        {
            GameObject player = new GameObject("Player") { layer = IgnoreRaycastLayer, tag = "Player" };
            player.AddComponent<NetworkObject>();
            SyncTransform(player, true);

            CharacterController body = player.AddComponent<CharacterController>();
            body.height = 1.4f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.7f, 0f);
            body.excludeLayers = 1 << WaterLayer;
            body.enabled = false;

            // Townsfolk steer around players. Not carving, as players keep moving.
            NavMeshObstacle obstacle = player.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.center = body.center;
            obstacle.radius = body.radius;
            obstacle.height = body.height;

            GameObject cameraObject = new GameObject("Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(player.transform, false);
            // Cat eye height.
            cameraObject.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1500f;
            camera.enabled = false;
            AudioListener listener = cameraObject.AddComponent<AudioListener>();
            listener.enabled = false;
            // Pitch, so others see where the rod points.
            SyncTransform(cameraObject, false);

            Transform rodTip = CreateRod(cameraObject.transform, out GameObject rod);
            Transform bobber = CreateProp("Bobber", PrimitiveType.Sphere, player.transform,
                CreateLitMaterial("Bobber", new Color(0.9f, 0.15f, 0.1f)));
            bobber.localScale = Vector3.one * 0.18f;

            LineRenderer line = player.AddComponent<LineRenderer>();
            line.sharedMaterial = CreateMaterial("Line", "Universal Render Pipeline/Unlit", Color.white);
            line.widthMultiplier = 0.008f;
            line.positionCount = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;

            FirstPersonController controller = player.AddComponent<FirstPersonController>();
            controller.enabled = false;
            Set(controller, "config", _movement);
            Set(controller, "cameraPivot", cameraObject.transform);
            Set(controller, "move", PlayerAction("Move"));
            Set(controller, "look", PlayerAction("Look"));
            Set(controller, "jump", PlayerAction("Jump"));
            Set(controller, "sprint", PlayerAction("Sprint"));
            Set(controller, "groundMask", 1 << DefaultLayer);
            Set(controller, "waterMask", 1 << WaterLayer);

            _upgrades = player.AddComponent<PlayerUpgrades>();
            Set(_upgrades, "catalog", _upgradeCatalog);
            Set(_upgrades, "player", controller);

            PlayerFishBucket bucket = player.AddComponent<PlayerFishBucket>();
            Set(bucket, "config", _fishing);
            Set(bucket, "upgrades", _upgrades);

            PlayerHands hands = player.AddComponent<PlayerHands>();
            PlayerHotbar hotbar = CreateHotbar(player, controller, hands, cameraObject.transform, rod,
                CreateHeldMop(cameraObject.transform));
            CreateMopper(player, controller, hotbar, cameraObject.transform);
            FishingController angler = player.AddComponent<FishingController>();
            Set(angler, "hotbar", hotbar);
            Set(angler, "upgrades", _upgrades);
            Set(angler, "rod", _rod);
            Set(angler, "config", _fishing);
            Set(angler, "player", controller);
            Set(angler, "bucket", bucket);
            Set(angler, "aim", cameraObject.transform);
            Set(angler, "rodTip", rodTip);
            Set(angler, "bobber", bobber);
            Set(angler, "line", line);
            Set(angler, "cast", PlayerAction("Attack"));
            Set(angler, "castMask", (1 << DefaultLayer) | (1 << WaterLayer));

            HudBuilder.Hud built = HudBuilder.Build(angler, bucket, controller, hands, cameraObject.transform,
                _catalog);
            GameObject hud = built.Root;
            HudBuilder.BuildHotbar(built, hotbar);
            CreateBuildTool(player, controller, hands, cameraObject.transform, built);
            CreateCarrier(player, controller, hands, cameraObject.transform, built);
            GameObject remoteBody = CreateCatFigure("RemoteBody", player.transform);
            CreateRider(player, controller, hands, cameraObject, built, remoteBody);
            hud.transform.SetParent(player.transform, false);
            hud.SetActive(false);

            LocalPlayerSetup setup = player.AddComponent<LocalPlayerSetup>();
            Set(setup, "controller", controller);
            Set(setup, "body", body);
            Set(setup, "view", camera);
            Set(setup, "listener", listener);
            Set(setup, "hud", hud);
            Set(setup, "remoteBody", remoteBody);
            Set(setup, "music", LoadOrCreateMusic());

            return SaveNetworkPrefab(player, PrefabPath);
        }

        private PlayerHotbar CreateHotbar(GameObject player, FirstPersonController controller, PlayerHands hands,
            Transform aim, GameObject rodVisual, GameObject mopVisual)
        {
            // Hidden until picked up.
            rodVisual.SetActive(false);
            mopVisual.SetActive(false);
            PlayerHotbar hotbar = player.AddComponent<PlayerHotbar>();
            Set(hotbar, "catalog", _equipment);
            Set(hotbar, "building", _catalog);
            Set(hotbar, "player", controller);
            Set(hotbar, "hands", hands);
            Set(hotbar, "aim", aim);
            Set(hotbar, "drop", PlayerAction("Drop"));
            SetSelectionInput(hotbar);

            SerializedObject serialized = new SerializedObject(hotbar);
            SerializedProperty held = serialized.FindProperty("held");
            held.arraySize = 2;
            held.GetArrayElementAtIndex(0).FindPropertyRelative("Item").objectReferenceValue = _rod;
            held.GetArrayElementAtIndex(0).FindPropertyRelative("Visual").objectReferenceValue = rodVisual;
            held.GetArrayElementAtIndex(1).FindPropertyRelative("Item").objectReferenceValue = _mop;
            held.GetArrayElementAtIndex(1).FindPropertyRelative("Visual").objectReferenceValue = mopVisual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hotbar;
        }

        private void CreateMopper(GameObject player, FirstPersonController controller, PlayerHotbar hotbar,
            Transform aim)
        {
            PlayerMop mopper = player.AddComponent<PlayerMop>();
            Set(mopper, "building", _catalog);
            Set(mopper, "player", controller);
            Set(mopper, "hotbar", hotbar);
            Set(mopper, "aim", aim);
            Set(mopper, "interact", PlayerAction("Interact"));
        }

        // Held to the right, the head out in front and low.
        private static GameObject CreateHeldMop(Transform cameraTransform)
        {
            Material handle = CreateLitMaterial("MopHandle", EquipmentPrefabBuilder.MopHandleColour);
            Material head = CreateLitMaterial("MopHead", EquipmentPrefabBuilder.MopHeadColour);
            Transform mop = new GameObject("HeldMop").transform;
            mop.SetParent(cameraTransform, false);

            Vector3 grip = new Vector3(0.5f, -0.45f, 0.65f);
            Vector3 end = new Vector3(0.3f, -0.48f, 1.45f);
            Transform pole = CreateProp("Pole", PrimitiveType.Cylinder, mop, handle);
            pole.localPosition = (grip + end) * 0.5f;
            pole.localRotation = Quaternion.FromToRotation(Vector3.up, end - grip);
            pole.localScale = new Vector3(0.03f, (end - grip).magnitude * 0.5f, 0.03f);
            CreateBox("Head", mop, head, end, new Vector3(0.3f, 0.09f, 0.14f));
            return mop.gameObject;
        }

        private static void SetSelectionInput(Object target)
        {
            Set(target, "selection.number", PlayerAction("Slot"));
            Set(target, "selection.wheel", PlayerAction("Scroll"));
            Set(target, "selection.previous", PlayerAction("Previous"));
            Set(target, "selection.next", PlayerAction("Next"));
        }

        private void CreateBuildTool(GameObject player, FirstPersonController controller, PlayerHands hands,
            Transform aim, HudBuilder.Hud hud)
        {
            Material allowed = CreateTransparentMaterial("PreviewAllowed", new Color(0.2f, 0.9f, 0.3f, 0.4f), 0f);
            Material refused = CreateTransparentMaterial("PreviewRefused", new Color(0.95f, 0.2f, 0.15f, 0.4f), 0f);
            PlacementPreview preview = CreateBuildPreview(player.transform, allowed, refused);

            PlayerBuilder builder = player.AddComponent<PlayerBuilder>();
            Set(builder, "catalog", _catalog);
            Set(builder, "player", controller);
            Set(builder, "hands", hands);
            Set(builder, "aim", aim);
            Set(builder, "preview", preview);
            Set(builder, "hint", hud.BuildHint);
            Set(builder, "rotate", PlayerAction("Rotate"));
            Set(builder, "place", PlayerAction("Place"));
            Set(builder, "cancel", PlayerAction("Remove"));
            Set(builder, "pickUp", PlayerAction("PickUp"));
            HudBuilder.BuildBuildMenu(hud, controller, builder, _catalog);
        }

        private static PlacementPreview CreateBuildPreview(Transform player, Material allowed, Material refused)
        {
            Transform root = new GameObject("BuildPreview").transform;
            root.SetParent(player, false);

            GameObject arrow = new GameObject("Arrow");
            arrow.transform.SetParent(root, false);
            arrow.AddComponent<MeshFilter>().sharedMesh = CreateArrowMesh();
            MeshRenderer renderer = arrow.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = allowed;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            PlacementPreview preview = root.gameObject.AddComponent<PlacementPreview>();
            Set(preview, "allowedMaterial", allowed);
            Set(preview, "refusedMaterial", refused);
            Set(preview, "arrow", renderer);
            return preview;
        }

        // Half a metre long, lying flat and pointing forward: a shaft and a head, both facing up.
        private static Mesh CreateArrowMesh()
        {
            Mesh mesh = new Mesh
            {
                name = "BuildArrow",
                vertices = new[]
                {
                    new Vector3(-0.06f, 0f, -0.25f), new Vector3(-0.06f, 0f, 0.03f), new Vector3(0.06f, 0f, 0.03f),
                    new Vector3(0.06f, 0f, -0.25f), new Vector3(-0.18f, 0f, 0.03f), new Vector3(0f, 0f, 0.25f),
                    new Vector3(0.18f, 0f, 0.03f)
                },
                triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 }
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            SaveGenerated(mesh, "BuildArrowMesh.asset");
            return mesh;
        }

        private void CreateCarrier(GameObject player, FirstPersonController controller, PlayerHands hands,
            Transform aim, HudBuilder.Hud hud)
        {
            // Low in view, so a carried crate does not cover what the player aims at.
            Transform holdPoint = new GameObject("HoldPoint").transform;
            holdPoint.SetParent(aim, false);
            holdPoint.localPosition = new Vector3(0f, -0.76f, 0.8f);

            PlayerCarrier carrier = player.AddComponent<PlayerCarrier>();
            Set(carrier, "products", _products);
            Set(carrier, "building", _catalog);
            Set(carrier, "player", controller);
            Set(carrier, "hands", hands);
            Set(carrier, "interactor", hud.Interactor);
            Set(carrier, "aim", aim);
            Set(carrier, "holdPoint", holdPoint);
            Set(carrier, "hint", hud.CarryHint);
            Set(carrier, "stock", PlayerAction("Place"));
            Set(carrier, "takeBack", PlayerAction("Remove"));
            HudBuilder.BuildComputerPanel(hud, controller, carrier, _upgrades, aim.GetComponent<Camera>());
        }

        private void CreateRider(GameObject player, FirstPersonController controller, PlayerHands hands,
            GameObject view, HudBuilder.Hud hud, GameObject model)
        {
            PlayerRider rider = player.AddComponent<PlayerRider>();
            Set(rider, "building", _catalog);
            Set(rider, "player", controller);
            Set(rider, "hands", hands);
            Set(rider, "upgrades", _upgrades);
            Set(rider, "interactor", hud.Interactor);
            Set(rider, "hint", hud.CarryHint);
            Set(rider, "model", model);
            VehicleFollowCamera follow = view.AddComponent<VehicleFollowCamera>();
            follow.enabled = false;
            Set(rider, "view", follow);
            Set(rider, "move", PlayerAction("Move"));
            Set(rider, "brake", PlayerAction("Jump"));
            Set(rider, "sprint", PlayerAction("Sprint"));
        }

        // Owner-authoritative position and rotation.
        private static void SyncTransform(GameObject target, bool position)
        {
            NetworkTransform sync = target.AddComponent<NetworkTransform>();
            Set(sync, "_synchronizePosition", position);
            Set(sync, "_synchronizeScale", false);
        }

        private static Transform CreateRod(Transform cameraTransform, out GameObject rodObject)
        {
            Material material = CreateLitMaterial("Rod", EquipmentPrefabBuilder.RodColour);
            Transform rod = CreateProp("Rod", PrimitiveType.Cylinder, cameraTransform, material);
            Vector3 grip = new Vector3(0.32f, -0.35f, 0.45f);
            Vector3 tip = new Vector3(0.28f, 0.05f, 1.35f);
            rod.localPosition = (grip + tip) * 0.5f;
            rod.localRotation = Quaternion.FromToRotation(Vector3.up, tip - grip);
            rod.localScale = new Vector3(0.025f, (tip - grip).magnitude * 0.5f, 0.025f);
            rodObject = rod.gameObject;

            Transform rodTip = new GameObject("RodTip").transform;
            rodTip.SetParent(cameraTransform, false);
            rodTip.localPosition = tip;
            return rodTip;
        }

        // Placeholder cat that other players see.
    }
}
