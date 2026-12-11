using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Editor
{
    /// Builds the bendable fishing rod and fits it to the player's held rod.
    internal static class FishingRodBuilder
    {
        private const string FishingFolder = "Assets/CatQuarium/Content/Aquatics/Fishing";
        private const string MeshPath = FishingFolder + "/Models/FishingRod.asset";
        private const string VisualPath = FishingFolder + "/Prefabs/FishingRodVisual.prefab";
        private const string MaterialPath = FishingFolder + "/Materials/Rod.mat";
        private const string PlayerPath = "Assets/CatQuarium/Content/Player/Prefabs/Player.prefab";
        private const string VisualName = "RodVisual";
        private const int BoneCount = 8;
        private const float Length = 1f;
        private const float BaseRadius = 0.0125f;
        private const float TipRadius = 0.004f;

        [MenuItem("Cat-Quarium/Build Fishing Rod")]
        internal static void Build()
        {
            if (EditorApplication.isPlaying) return;

            GameObject visual = BuildVisual();
            FitToPlayer(visual);
            AssetDatabase.SaveAssets();
        }

        private static GameObject BuildVisual()
        {
            AssetDatabase.DeleteAsset(MeshPath);
            Mesh mesh = RodMeshBuilder.Build(BoneCount, Length, BaseRadius, TipRadius);
            AssetDatabase.CreateAsset(mesh, MeshPath);

            GameObject root = new GameObject(VisualName);
            Transform[] bones = new Transform[BoneCount];
            float boneLength = Length / BoneCount;
            Transform parent = root.transform;
            for (int i = 0; i < BoneCount; i++)
            {
                Transform bone = new GameObject($"Bone{i}").transform;
                bone.SetParent(parent, false);
                bone.localPosition = i == 0 ? Vector3.zero : new Vector3(0f, boneLength, 0f);
                bones[i] = bone;
                parent = bone;
            }

            Transform tip = new GameObject("RodTip").transform;
            tip.SetParent(parent, false);
            tip.localPosition = new Vector3(0f, boneLength, 0f);

            SkinnedMeshRenderer skin = root.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            RodBender bender = root.AddComponent<RodBender>();
            SerializedObject serialized = new SerializedObject(bender);
            SerializedProperty list = serialized.FindProperty("bones");
            list.arraySize = BoneCount;
            for (int i = 0; i < BoneCount; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = bones[i];
            }

            serialized.FindProperty("tip").objectReferenceValue = tip;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, VisualPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void FitToPlayer(GameObject visualPrefab)
        {
            GameObject player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                FishingController fishing = player.GetComponentInChildren<FishingController>(true);
                FirstPersonController controller = player.GetComponentInChildren<FirstPersonController>(true);
                SerializedObject fishingObject = new SerializedObject(fishing);
                SerializedObject controllerObject = new SerializedObject(controller);
                Transform aim = (Transform)fishingObject.FindProperty("aim").objectReferenceValue;
                Transform held = FindChild(aim, "Rod");
                Transform oldTip = FindChild(aim, "RodTip");

                Transform existing = held.Find(VisualName);
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                // The held rod was a stretched primitive; only its place in the hand is kept.
                Object.DestroyImmediate(held.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(held.GetComponent<MeshFilter>());
                foreach (Collider collider in held.GetComponents<Collider>())
                {
                    Object.DestroyImmediate(collider);
                }

                held.localScale = Vector3.one;
                GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, held);
                visual.transform.localPosition = new Vector3(0f, -Length * 0.5f, 0f);
                visual.transform.localRotation = Quaternion.identity;

                RodBender bender = visual.GetComponent<RodBender>();

                fishingObject.FindProperty("rodBender").objectReferenceValue = bender;
                fishingObject.FindProperty("move").objectReferenceValue =
                    controllerObject.FindProperty("move").objectReferenceValue;
                fishingObject.FindProperty("look").objectReferenceValue =
                    controllerObject.FindProperty("look").objectReferenceValue;
                fishingObject.ApplyModifiedPropertiesWithoutUndo();

                if (oldTip != null)
                {
                    Object.DestroyImmediate(oldTip.gameObject);
                }

                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        private static Transform FindChild(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }

            Debug.LogError($"{PlayerPath} has no child named {name} under {root.name}.");
            return null;
        }
    }
}
