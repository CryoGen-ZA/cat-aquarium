using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Editor.Items
{
    /// <summary>
    /// Every item in the game in one window: prices to compare and change down the list, and the selected item's
    /// settings and model beside it.
    /// </summary>
    public class ItemEditorWindow : EditorWindow
    {
        private const float ListWidth = 430f;
        private const float ThumbnailSize = 32f;
        private const float PreviewSize = 160f;
        private const float PriceWidth = 62f;
        // How often thumbnails Unity is still drawing are asked for again.
        private const long PreviewMilliseconds = 300;

        [SerializeField] private int tab;
        [SerializeField] private int selected;
        [SerializeField] private string search = string.Empty;

        private readonly Dictionary<Object, SerializedObject> _assets = new Dictionary<Object, SerializedObject>();
        private readonly List<(Image image, System.Func<Texture> picture)> _pictures =
            new List<(Image, System.Func<Texture>)>();
        private readonly HashSet<Object> _edited = new HashSet<Object>();

        private ItemCategory[] _categories;
        private List<ItemEntry> _entries;
        private Toolbar _tabs;
        private ScrollView _list;
        private ScrollView _details;

        [MenuItem("Cat-Quarium/Item Editor")]
        public static void Open()
        {
            ItemEditorWindow window = GetWindow<ItemEditorWindow>("Item Editor");
            window.minSize = new Vector2(820f, 420f);
        }

        /// Shows a tab, by position, and one of its items.
        public void ShowItem(int category, int item)
        {
            tab = category;
            selected = item;
            search = string.Empty;
            Rebuild();
        }

        private void CreateGUI()
        {
            _categories = ItemCategory.All();
            _tabs = new Toolbar();
            rootVisualElement.Add(_tabs);

            VisualElement columns = new VisualElement();
            columns.style.flexDirection = FlexDirection.Row;
            columns.style.flexGrow = 1f;
            rootVisualElement.Add(columns);

            VisualElement left = new VisualElement();
            left.style.width = ListWidth;
            left.style.flexShrink = 0f;
            ToolbarSearchField field = new ToolbarSearchField { value = search };
            field.style.width = StyleKeyword.Auto;
            field.RegisterValueChangedCallback(change =>
            {
                search = change.newValue;
                BuildList();
            });
            left.Add(field);
            _list = new ScrollView(ScrollViewMode.Vertical);
            left.Add(_list);
            columns.Add(left);

            _details = new ScrollView(ScrollViewMode.Vertical);
            _details.style.flexGrow = 1f;
            _details.style.paddingLeft = 10f;
            _details.style.paddingRight = 6f;
            columns.Add(_details);

            rootVisualElement.schedule.Execute(RefreshPictures).Every(PreviewMilliseconds);
            Rebuild();
        }

        private void OnEnable()
        {
            Undo.undoRedoPerformed += RefreshPictures;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshPictures;
            SaveEdited();
        }

        private void OnLostFocus()
        {
            SaveEdited();
        }

        // Catalogs may have been changed elsewhere.
        private void OnProjectChange()
        {
            if (_list != null)
            {
                Rebuild();
            }
        }

        private void Rebuild()
        {
            if (_list == null) return;

            tab = Mathf.Clamp(tab, 0, _categories.Length - 1);
            _entries = _categories[tab].List();
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, _entries.Count - 1));
            _assets.Clear();

            _tabs.Clear();
            for (int i = 0; i < _categories.Length; i++)
            {
                int index = i;
                ToolbarToggle toggle = new ToolbarToggle { text = _categories[i].Title };
                toggle.SetValueWithoutNotify(i == tab);
                toggle.RegisterValueChangedCallback(_ => ShowItem(index, 0));
                _tabs.Add(toggle);
            }

            BuildList();
            BuildDetails();
        }

        private void BuildList()
        {
            ItemCategory category = _categories[tab];
            _list.Clear();
            _pictures.Clear();
            string group = null;
            for (int i = 0; i < _entries.Count; i++)
            {
                ItemEntry entry = _entries[i];
                SerializedObject asset = Serialized(entry.Asset);
                string name = entry.NameIn(asset);
                if (name.IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                if (entry.Group != null && entry.Group != group)
                {
                    group = entry.Group;
                    Label heading = new Label(group);
                    heading.style.unityFontStyleAndWeight = FontStyle.Bold;
                    heading.style.marginTop = 6f;
                    heading.style.marginLeft = 4f;
                    _list.Add(heading);
                }

                _list.Add(Row(category, entry, asset, i));
            }
        }

        private VisualElement Row(ItemCategory category, ItemEntry entry, SerializedObject asset, int index)
        {
            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.height = ThumbnailSize + 6f;
            if (index == selected)
            {
                row.style.backgroundColor = new Color(0.24f, 0.48f, 0.9f, 0.35f);
            }

            row.RegisterCallback<MouseDownEvent>(_ => Select(index), TrickleDown.TrickleDown);
            row.Add(Picture(ThumbnailSize, () => Thumbnail(category, entry)));

            Label name = new Label(entry.NameIn(asset));
            name.style.flexGrow = 1f;
            name.style.flexShrink = 1f;
            name.style.marginLeft = 6f;
            name.style.overflow = Overflow.Hidden;
            name.TrackPropertyValue(entry.Find(asset, "displayName") ?? entry.Find(asset, "name")
                ?? asset.FindProperty("m_Name"), _ => name.text = entry.NameIn(asset));
            row.Add(name);

            foreach ((string field, string label) in category.Prices)
            {
                SerializedProperty price = entry.Find(asset, field);
                if (price == null) continue;

                Label caption = new Label(label);
                caption.style.opacity = 0.6f;
                row.Add(caption);
                IntegerField box = new IntegerField { isDelayed = true, tooltip = $"{label}, in Fins" };
                box.style.width = PriceWidth;
                box.BindProperty(price);
                box.TrackPropertyValue(price, _ => _edited.Add(entry.Asset));
                row.Add(box);
            }

            return row;
        }

        private void Select(int index)
        {
            if (index == selected) return;

            selected = index;
            // Next update, so a click on a price box reaches the box before the row is rebuilt.
            rootVisualElement.schedule.Execute(() =>
            {
                Highlight();
                BuildDetails();
            });
        }

        private void Highlight()
        {
            int shown = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].NameIn(Serialized(_entries[i].Asset))
                    .IndexOf(search, System.StringComparison.OrdinalIgnoreCase) < 0) continue;

                // Headings sit between the rows, and have no height set.
                while (_list[shown] is Label)
                {
                    shown++;
                }

                _list[shown].style.backgroundColor = i == selected
                    ? new Color(0.24f, 0.48f, 0.9f, 0.35f)
                    : Color.clear;
                shown++;
            }
        }

        private void BuildDetails()
        {
            _details.Clear();
            _details.Unbind();
            if (_entries.Count == 0)
            {
                _details.Add(new HelpBox("Nothing found. Is the catalog for this tab in Content?",
                    HelpBoxMessageType.Info));
                return;
            }

            ItemCategory category = _categories[tab];
            ItemEntry entry = _entries[selected];
            SerializedObject asset = new SerializedObject(entry.Asset);

            Label title = new Label(entry.NameIn(asset));
            title.style.fontSize = 18f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginTop = 6f;
            title.style.marginBottom = 6f;
            _details.Add(title);
            _details.Add(Buttons(category, entry, asset));

            VisualElement settings = new VisualElement();
            if (entry.IsElement)
            {
                SerializedProperty element = asset.FindProperty(entry.Element);
                SerializedProperty child = element.Copy();
                SerializedProperty end = element.GetEndProperty();
                bool first = true;
                while (child.NextVisible(first) && !SerializedProperty.EqualContents(child, end))
                {
                    first = false;
                    settings.Add(new PropertyField(child.Copy()));
                }

                settings.Bind(asset);
            }
            else
            {
                settings.Add(new InspectorElement(asset));
            }

            settings.TrackSerializedObjectValue(asset, _ => _edited.Add(entry.Asset));
            _details.Add(settings);
            AddModel(category, entry, asset);
            if (entry.Asset is FishSO fish)
            {
                FishModelSection model = new FishModelSection(fish, asset);
                model.TrackSerializedObjectValue(asset, _ => _edited.Add(fish));
                _details.Add(model);
            }
        }

        private VisualElement Buttons(ItemCategory category, ItemEntry entry, SerializedObject asset)
        {
            VisualElement line = new VisualElement();
            line.style.flexDirection = FlexDirection.Row;
            line.style.flexWrap = Wrap.Wrap;
            line.style.marginBottom = 8f;
            line.Add(new Button(() => EditorGUIUtility.PingObject(entry.Asset)) { text = "Show in project" });

            GameObject prefab = PrefabOf(category, entry, asset);
            if (prefab != null)
            {
                line.Add(new Button(() => AssetDatabase.OpenAsset(prefab)) { text = "Open prefab" });
            }

            // Lamps and substrates are elements too, and copy the same way as rocks.
            if (category.CanDuplicate)
            {
                TextField name = new TextField { value = entry.NameIn(asset) + " copy" };
                name.style.width = 180f;
                name.style.marginLeft = 20f;
                line.Add(name);
                line.Add(new Button(() => Duplicate(category, entry, name.value)) { text = "Duplicate" });
            }

            return line;
        }

        private void Duplicate(ItemCategory category, ItemEntry entry, string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return;

            SaveEdited();
            if (entry.IsElement)
            {
                // The path reads list.Array.data[index].
                string list = entry.Element.Substring(0, entry.Element.IndexOf('.'));
                int open = entry.Element.LastIndexOf('[') + 1;
                int index = int.Parse(entry.Element.Substring(open, entry.Element.Length - open - 1));
                int added = ItemDuplicator.DuplicateElement(entry.Asset, list, index, displayName.Trim());
                Reveal(e => e.Element == $"{list}.Array.data[{added}]");
            }
            else
            {
                (Object catalog, string list) = category.Catalog();
                ScriptableObject copy = ItemDuplicator.Duplicate((ScriptableObject)entry.Asset, displayName.Trim(),
                    catalog, list, category.PrefabField);
                Reveal(e => e.Asset == copy);
            }
        }

        private void Reveal(System.Predicate<ItemEntry> match)
        {
            search = string.Empty;
            selected = Mathf.Max(0, _categories[tab].List().FindIndex(match));
            Rebuild();
        }

        private void AddModel(ItemCategory category, ItemEntry entry, SerializedObject asset)
        {
            GameObject prefab = PrefabOf(category, entry, asset);
            if (prefab == null) return;

            Label heading = new Label("Model");
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginTop = 12f;
            _details.Add(heading);
            _details.Add(Picture(PreviewSize, () => AssetPreview.GetAssetPreview(prefab)));

            MeshFilter[] parts = PrefabParts.Of(prefab);
            for (int i = 0; i < parts.Length; i++)
            {
                int part = i;
                Foldout fold = new Foldout { text = parts[i].name, value = parts.Length <= 6 };
                ObjectField mesh = new ObjectField("Mesh")
                    { objectType = typeof(Mesh), value = parts[i].sharedMesh, allowSceneObjects = false };
                mesh.RegisterValueChangedCallback(change =>
                {
                    PrefabParts.SetMesh(prefab, part, (Mesh)change.newValue);
                    BuildDetails();
                });
                fold.Add(mesh);

                Renderer renderer = parts[i].GetComponent<Renderer>();
                Material[] materials = renderer != null ? renderer.sharedMaterials : new Material[0];
                for (int m = 0; m < materials.Length; m++)
                {
                    int slot = m;
                    ObjectField material = new ObjectField(materials.Length > 1 ? $"Material {m + 1}" : "Material")
                        { objectType = typeof(Material), value = materials[m], allowSceneObjects = false };
                    material.RegisterValueChangedCallback(change =>
                    {
                        PrefabParts.SetMaterial(prefab, part, slot, (Material)change.newValue);
                        BuildDetails();
                    });
                    fold.Add(material);
                }

                // Clicking on pieces in a display tank reads their triangles.
                if (entry.IsElement && parts[i].sharedMesh != null && !parts[i].sharedMesh.isReadable)
                {
                    fold.Add(new HelpBox("Turn on Read/Write in this mesh's import settings, or the piece cannot be "
                        + "clicked in game.", HelpBoxMessageType.Warning));
                }

                _details.Add(fold);
            }
        }

        private static GameObject PrefabOf(ItemCategory category, ItemEntry entry, SerializedObject asset)
        {
            if (category.PrefabField == null) return null;

            Object reference = entry.Find(asset, category.PrefabField)?.objectReferenceValue;
            return reference is Component component ? component.gameObject : reference as GameObject;
        }

        // The icon if there is one, else whatever shows best what the item looks like.
        private Texture Thumbnail(ItemCategory category, ItemEntry entry)
        {
            SerializedObject asset = Serialized(entry.Asset);
            asset.Update();
            if (entry.Find(asset, "icon")?.objectReferenceValue is Sprite icon) return AssetPreview.GetAssetPreview(icon);
            if (entry.Find(asset, "sideImage")?.objectReferenceValue is Texture2D side) return side;

            GameObject prefab = PrefabOf(category, entry, asset);
            if (prefab != null) return AssetPreview.GetAssetPreview(prefab);

            Object material = entry.Find(asset, "material")?.objectReferenceValue;
            return material != null ? AssetPreview.GetAssetPreview(material) : null;
        }

        private Image Picture(float size, System.Func<Texture> picture)
        {
            Image image = new Image { image = picture(), scaleMode = ScaleMode.ScaleToFit };
            image.style.width = size;
            image.style.height = size;
            image.style.flexShrink = 0f;
            image.style.marginLeft = 4f;
            _pictures.Add((image, picture));
            return image;
        }

        private void RefreshPictures()
        {
            for (int i = _pictures.Count - 1; i >= 0; i--)
            {
                (Image image, System.Func<Texture> picture) = _pictures[i];
                // Those from details since rebuilt are no longer on screen.
                if (image.panel == null)
                {
                    _pictures.RemoveAt(i);
                    continue;
                }

                image.image = picture();
            }
        }

        private SerializedObject Serialized(Object asset)
        {
            if (!_assets.TryGetValue(asset, out SerializedObject serialized))
            {
                serialized = new SerializedObject(asset);
                _assets.Add(asset, serialized);
            }

            return serialized;
        }

        private void SaveEdited()
        {
            foreach (Object asset in _edited)
            {
                if (asset != null)
                {
                    AssetDatabase.SaveAssetIfDirty(asset);
                }
            }

            _edited.Clear();
        }
    }
}
