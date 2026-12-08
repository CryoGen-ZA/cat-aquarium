using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatQuarium.UI;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace CatQuarium.Editor
{
    /// Asset, scene object and UI helpers shared by the scene builders.
    internal static class BuilderUtility
    {
        internal const string Root = "Assets/CatQuarium";
        private const string GeneratedFolder = Root + "/Generated";

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            AssetDatabase.CreateFolder(Path.GetDirectoryName(path), Path.GetFileName(path));
        }

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// Writes an asset into the generated folder, replacing any earlier one of that name.
        internal static void SaveGenerated(Object asset, string fileName)
        {
            string path = $"{GeneratedFolder}/{fileName}";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        // An existing material is updated, not replaced: a prefab that saves unchanged is not reloaded, and would be
        // left pointing at a deleted one.
        internal static Material CreateMaterial(string name, string shader, Color colour)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>($"{GeneratedFolder}/{name}.mat");
            bool isNew = material == null;
            if (isNew)
            {
                material = new Material(Shader.Find(shader)) { name = name };
            }
            else if (material.shader.name != shader)
            {
                material.shader = Shader.Find(shader);
            }

            material.SetColor("_BaseColor", colour);
            if (isNew)
            {
                SaveGenerated(material, name + ".mat");
            }
            else
            {
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        /// A fully matte material.
        internal static Material CreateLitMaterial(string name, Color colour)
        {
            Material material = CreateMaterial(name, "Universal Render Pipeline/Lit", colour);
            SetShine(material, 0f);
            return material;
        }

        // At no smoothness URP still lays a pale sheen over surfaces seen at a shallow angle, so a matte material has
        // its highlights and reflections switched off as well. Both ways round, as existing materials are reused.
        private static void SetShine(Material material, float smoothness)
        {
            bool matte = smoothness <= 0f;
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_SpecularHighlights", matte ? 0f : 1f);
            material.SetFloat("_EnvironmentReflections", matte ? 0f : 1f);
            SetKeyword(material, "_SPECULARHIGHLIGHTS_OFF", matte);
            SetKeyword(material, "_ENVIRONMENTREFLECTIONS_OFF", matte);
        }

        private static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        internal static Material CreateTransparentMaterial(string name, Color colour, float smoothness)
        {
            Material material = CreateLitMaterial(name, colour);
            SetShine(material, smoothness);
            material.SetFloat("_Surface", 1f);
            // Left on, URP premultiplies alpha when it validates the material, fading it against the blend set here.
            material.SetFloat("_BlendModePreserveSpecular", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        internal static Transform CreateBox(string name, Transform parent, Material material, Vector3 position,
            Vector3 size)
        {
            Transform box = CreateProp(name, PrimitiveType.Cube, parent, material);
            box.localPosition = position;
            box.localScale = size;
            return box;
        }

        /// A box with a collider.
        internal static Transform CreateSolid(string name, Transform parent, Material material, Vector3 position,
            Vector3 size)
        {
            Transform box = CreateBox(name, parent, material, position, size);
            box.gameObject.AddComponent<BoxCollider>();
            return box;
        }

        internal static void SetArray(Object target, string field, IReadOnlyList<Object> values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty list = serialized.FindProperty(field);
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Saves a networked prefab and destroys the scene object it was made from.
        /// </summary>
        /// <remarks>
        /// Keeps the id FishNet gave an existing prefab: while it is missing, FishNet reports prefabs as clashing.
        /// </remarks>
        internal static NetworkObject SaveNetworkPrefab(GameObject root, string path)
        {
            const string idField = "<AssetPathHash>k__BackingField";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                SerializedObject previous = new SerializedObject(existing.GetComponent<NetworkObject>());
                SerializedObject next = new SerializedObject(root.GetComponent<NetworkObject>());
                next.FindProperty(idField).ulongValue = previous.FindProperty(idField).ulongValue;
                next.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<NetworkObject>();
        }

        internal static InputActionReference PlayerAction(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath("Assets/InputSystem_Actions.inputactions")
                .OfType<InputActionReference>()
                .First(reference => reference.action.actionMap.name == "Player" && reference.action.name == name);
        }

        /// A placeholder cat standing on its parent's origin and facing forward; ginger unless given other fur.
        internal static GameObject CreateCatFigure(string name, Transform parent, Material fur = null)
        {
            if (fur == null)
            {
                fur = CreateLitMaterial("Fur", new Color(0.9f, 0.55f, 0.2f));
            }

            Material eyes = CreateLitMaterial("Eyes", new Color(0.05f, 0.05f, 0.05f));
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);

            Transform torso = CreateProp("Torso", PrimitiveType.Capsule, root, fur);
            torso.localPosition = new Vector3(0f, 0.5f, 0f);
            torso.localScale = new Vector3(0.55f, 0.5f, 0.45f);
            Transform head = CreateProp("Head", PrimitiveType.Sphere, root, fur);
            head.localPosition = new Vector3(0f, 1.2f, 0f);
            head.localScale = Vector3.one * 0.5f;

            for (int side = -1; side <= 1; side += 2)
            {
                Transform ear = CreateProp("Ear", PrimitiveType.Cube, root, fur);
                ear.localPosition = new Vector3(side * 0.15f, 1.43f, 0f);
                ear.localRotation = Quaternion.Euler(0f, 0f, 45f);
                ear.localScale = new Vector3(0.15f, 0.15f, 0.08f);
                Transform eye = CreateProp("Eye", PrimitiveType.Sphere, root, eyes);
                eye.localPosition = new Vector3(side * 0.1f, 1.25f, 0.23f);
                eye.localScale = Vector3.one * 0.07f;
            }

            return root.gameObject;
        }

        /// Creates a primitive without a collider.
        internal static Transform CreateProp(string name, PrimitiveType type, Transform parent, Material material)
        {
            GameObject prop = GameObject.CreatePrimitive(type);
            prop.name = name;
            Object.DestroyImmediate(prop.GetComponent<Collider>());
            prop.transform.SetParent(parent, false);
            prop.GetComponent<MeshRenderer>().sharedMaterial = material;
            return prop.transform;
        }

        /// Sets a private serialized reference, string, number, enum, layer mask or flag field.
        internal static void Set(Object target, string field, object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (value is string text)
            {
                property.stringValue = text;
            }
            else if (value is int number)
            {
                property.intValue = number;
            }
            else if (value is float amount)
            {
                property.floatValue = amount;
            }
            else if (value is bool flag)
            {
                property.boolValue = flag;
            }
            else
            {
                property.objectReferenceValue = (Object)value;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Shows a layout from the UI folder on a game object, over the screen.
        internal static UIDocument AddDocument(GameObject host, string layout)
        {
            return AddDocument(host, layout, "ScreenPanel", settings =>
            {
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.referenceResolution = new Vector2Int(1920, 1080);
                settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                settings.match = 0.5f;
            });
        }

        /// <summary>
        /// Creates text standing in the world, readable from its negative Z side.
        /// </summary>
        /// <param name="size">Width and height in metres.</param>
        /// <param name="pixelsPerMetre">Higher makes the lettering smaller relative to the style's sizes.</param>
        internal static DocumentLabel CreateWorldText(string layout, Transform parent, Vector3 position,
            Quaternion rotation, Vector2 size, float pixelsPerMetre)
        {
            // UI Toolkit draws 100 pixels to a unit.
            const float panelPixelsPerUnit = 100f;
            GameObject host = new GameObject(layout);
            host.transform.SetParent(parent, false);
            host.transform.localPosition = position;
            host.transform.localRotation = rotation;
            host.transform.localScale = Vector3.one * (panelPixelsPerUnit / pixelsPerMetre);

            UIDocument document = AddDocument(host, layout, "WorldPanel", ConfigureWorldPanel);
            document.worldSpaceSizeMode = WorldSpaceSizeMode.Fixed;
            document.worldSpaceSize = size * pixelsPerMetre;
            document.pivot = Pivot.Center;
            return AddLabel(host, document, "label");
        }

        /// A board with text on one side. World-space UI, unlike TextMesh, is hidden by geometry in front of it.
        internal static Transform CreateSign(Transform parent, Material board, string text, Vector3 position,
            Vector2 size, Vector3 facing)
        {
            const float pixelsPerMetre = 100f;
            Transform backing = CreateBox("SignBoard", parent, board, position, new Vector3(size.x, size.y, 0.1f));

            // Text is readable from its negative Z side.
            DocumentLabel label = CreateWorldText("Sign", parent, position + facing * 0.07f,
                Quaternion.LookRotation(-facing), size, pixelsPerMetre);
            label.Text = text;
            return backing;
        }

        /// Lets scripts write to a label of a document.
        internal static DocumentLabel AddLabel(GameObject host, UIDocument document, string elementName)
        {
            DocumentLabel label = host.AddComponent<DocumentLabel>();
            Set(label, "document", document);
            Set(label, "elementName", elementName);
            return label;
        }

        private static void ConfigureWorldPanel(PanelSettings settings)
        {
            // "Keep": otherwise each document adds a collider for pointer input, which would get in the way of aiming and
            // placing. Not exposed to scripts.
            const int keepColliders = 1;
            settings.renderMode = PanelRenderMode.WorldSpace;
            SerializedObject serialized = new SerializedObject(settings);
            serialized.FindProperty("m_RenderMode").enumValueIndex = (int)PanelRenderMode.WorldSpace;
            serialized.FindProperty("m_ColliderUpdateMode").enumValueIndex = keepColliders;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static UIDocument AddDocument(GameObject host, string layout, string panelName,
            System.Action<PanelSettings> configure)
        {
            const string folder = Root + "/UI";
            PanelSettings settings = LoadOrCreate<PanelSettings>($"{folder}/{panelName}.asset");
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{folder}/GameTheme.tss");
            configure(settings);
            EditorUtility.SetDirty(settings);

            UIDocument document = host.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{folder}/{layout}.uxml");
            return document;
        }
    }
}
