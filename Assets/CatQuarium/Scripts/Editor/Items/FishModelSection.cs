using CatQuarium.Aquatics.Fishing;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Editor.Items
{
    /// The part of the item editor that makes a fish's model from a picture and shows the result.
    public class FishModelSection : VisualElement
    {
        private const int PreviewWidth = 360;
        private const int PreviewHeight = 240;
        // Turned a little, so that its thickness shows.
        private const float PreviewTurn = 30f;

        private readonly FishSO _fish;
        private readonly Image _preview = new Image { scaleMode = ScaleMode.ScaleToFit };
        private readonly HelpBox _problem = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
        private readonly VisualElement _surface = new VisualElement();
        private Texture2D _picture;

        public FishModelSection(FishSO fish, SerializedObject asset)
        {
            _fish = fish;
            Label heading = new Label("Model");
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginTop = 12f;
            Add(heading);

            ObjectField image = new ObjectField("Side image")
                { objectType = typeof(Texture2D), allowSceneObjects = false };
            image.tooltip = "The fish seen from the side, with a transparent background.";
            image.BindProperty(asset.FindProperty("sideImage"));
            Add(image);
            Slider thickness = new Slider("Thickness", 0.05f, 0.4f) { showInputField = true };
            thickness.tooltip = "How wide it is at its widest, as a share of its length.";
            thickness.BindProperty(asset.FindProperty("thickness"));
            Add(thickness);
            Toggle facesLeft = new Toggle("Faces left") { tooltip = "Tick if the fish's nose is on the left." };
            facesLeft.BindProperty(asset.FindProperty("facesLeft"));
            Add(facesLeft);

            Button generate = new Button(() =>
            {
                asset.ApplyModifiedProperties();
                Show(FishMeshBuilder.Generate(_fish));
            }) { text = "Generate model" };
            generate.style.alignSelf = Align.FlexStart;
            Add(generate);
            Add(_problem);
            Add(_surface);

            _preview.style.width = PreviewWidth;
            _preview.style.height = PreviewHeight;
            Add(_preview);
            RegisterCallback<DetachFromPanelEvent>(_ => Discard());
            RegisterCallback<AttachToPanelEvent>(_ => Show(null));
        }

        private void Show(string problem)
        {
            _problem.text = problem ?? string.Empty;
            _problem.style.display = problem != null ? DisplayStyle.Flex : DisplayStyle.None;

            ShowSurface();
            Redraw();
        }

        private void Redraw()
        {
            Discard();
            if (_fish.HasModel)
            {
                _picture = Render(_fish.Model, _fish.ModelMaterial);
            }

            _preview.image = _picture;
            _preview.style.display = _picture != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // How the model catches the light, kept on its material.
        private void ShowSurface()
        {
            _surface.Clear();
            Material material = _fish.ModelMaterial;
            if (!_fish.HasModel || !material.HasProperty("_Roughness")) return;

            Slider roughness = new Slider("Roughness", 0f, 1f)
                { showInputField = true, value = material.GetFloat("_Roughness") };
            roughness.tooltip = "0 is glossy and wet, 1 is matte.";
            roughness.RegisterValueChangedCallback(change =>
                Change(material, () => material.SetFloat("_Roughness", change.newValue)));
            _surface.Add(roughness);
            _surface.Add(Map(material, "_RoughnessMap", "Roughness map",
                "Greyscale: white is rough, black glossy. Turn off sRGB in its import settings."));

            ColorField specular = new ColorField("Specular colour")
                { showAlpha = false, value = material.GetColor("_SpecColor") };
            specular.tooltip = "The colour and strength of the shine. Keep it dark: near white turns the fish into a mirror.";
            specular.RegisterValueChangedCallback(change =>
                Change(material, () => material.SetColor("_SpecColor", change.newValue)));
            _surface.Add(specular);
            _surface.Add(Map(material, "_SpecGlossMap", "Specular map", "Multiplied by the specular colour."));
        }

        private ObjectField Map(Material material, string property, string label, string tooltip)
        {
            ObjectField field = new ObjectField(label)
            {
                objectType = typeof(Texture2D), allowSceneObjects = false, value = material.GetTexture(property),
                tooltip = tooltip
            };
            field.RegisterValueChangedCallback(change =>
                Change(material, () => material.SetTexture(property, (Texture2D)change.newValue)));
            return field;
        }

        private void Change(Material material, System.Action change)
        {
            Undo.RecordObject(material, "Change fish material");
            change();
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            Redraw();
        }

        private void Discard()
        {
            if (_picture != null)
            {
                Object.DestroyImmediate(_picture);
            }
        }

        private static Texture2D Render(Mesh mesh, Material material)
        {
            PreviewRenderUtility studio = new PreviewRenderUtility();
            try
            {
                studio.BeginStaticPreview(new Rect(0f, 0f, PreviewWidth, PreviewHeight));
                studio.camera.orthographic = true;
                studio.camera.orthographicSize = 0.4f;
                studio.camera.nearClipPlane = 0.1f;
                studio.camera.farClipPlane = 10f;
                studio.camera.transform.position = new Vector3(0f, 0f, -3f);
                studio.lights[0].intensity = 1.3f;
                studio.lights[0].transform.rotation = Quaternion.Euler(35f, 25f, 0f);
                studio.ambientColor = new Color(0.45f, 0.45f, 0.45f);
                studio.DrawMesh(mesh, Matrix4x4.Rotate(Quaternion.Euler(0f, PreviewTurn, 0f)), material, 0);
                studio.Render(true);
                return studio.EndStaticPreview();
            }
            finally
            {
                studio.Cleanup();
            }
        }
    }
}
