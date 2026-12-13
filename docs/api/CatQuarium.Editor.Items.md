# CatQuarium.Editor.Items

[API index](README.md)

## FishMeshBuilder

```csharp
public static class FishMeshBuilder
```

Source: [FishMeshBuilder.cs](../../Assets/CatQuarium/Scripts/Editor/Items/FishMeshBuilder.cs)

Makes a fish model from a picture of one seen from the side. The outline is puffed out into a body, most where the fish is deepest and hardly at all in fins and tail, and the picture is painted on both sides.

**Fields**

```csharp
public const string Folder = "Assets/CatQuarium/Content/Aquatics/Fishing/Models"
```

**Methods**

```csharp
public static Mesh Build(Color32[] pixels, int width, int height, float thickness, bool facesLeft, out string problem)
```

Builds the mesh: one unit long along X, nose towards +X, centred on its middle.

- `pixels`: The picture, row by row from the bottom.
- `width`: Its width in pixels.
- `height`: Its height in pixels.
- `thickness`: Width at the widest point, as a share of the length.
- `facesLeft`: Whether the nose is on the left of the picture.
- `problem`: Why no mesh could be made, or null.
- Returns: The mesh, or null.

```csharp
public static string Generate(FishSO fish)
```

Makes or updates a species' model and material from its picture, and gives them to it.

- Returns: Why it could not be done, or null.

## FishModelSection

```csharp
public class FishModelSection : VisualElement
```

Source: [FishModelSection.cs](../../Assets/CatQuarium/Scripts/Editor/Items/FishModelSection.cs)

The part of the item editor that makes a fish's model from a picture and shows the result.

**Constructors**

```csharp
public FishModelSection(FishSO fish, SerializedObject asset)
```

## ItemCategory

```csharp
public class ItemCategory
```

Source: [ItemCategory.cs](../../Assets/CatQuarium/Scripts/Editor/Items/ItemCategory.cs)

A tab of the item editor: which catalog its items come from, and which of their fields are prices and models.

**Fields**

```csharp
public string Title
```

```csharp
public (string field, string label)[] Prices
```

Fields shown for editing right in the list, with what to call them.

```csharp
public string PrefabField
```

The field holding the item's prefab, or null if it has none.

```csharp
public bool CanDuplicate
```

Whether its items can be copied to make new ones.

```csharp
public Func<List<ItemEntry>> List
```

```csharp
public Func<(Object catalog, string list)> Catalog
```

The catalog and the name of its list that new items are added to. Unused for elements of a list.

**Methods**

```csharp
public static ItemCategory[] All()
```

Every tab, in the order shown.

## ItemDuplicator

```csharp
public static class ItemDuplicator
```

Source: [ItemDuplicator.cs](../../Assets/CatQuarium/Scripts/Editor/Items/ItemDuplicator.cs)

Makes a new item out of an existing one. The copy gets its own prefab, so changing its model leaves the original alone, and goes at the end of the catalog, since saves and co-op refer to items by their place in it.

**Methods**

```csharp
public static ScriptableObject Duplicate(ScriptableObject original, string displayName, Object catalog, string list, string prefabField)
```

Copies an item that is an asset of its own.

- `original`: The item to copy.
- `displayName`: What the copy is called in game. Its file is named after it.
- `catalog`: The asset listing every such item.
- `list`: The name of the catalog's list.
- `prefabField`: The item's field holding its prefab, or null if it has none.
- Returns: The copy.

```csharp
public static int DuplicateElement(Object catalog, string list, int index, string displayName)
```

Copies an item that is one element of a list in a catalog, such as a rock for the display tank.

- `catalog`: The asset holding the list.
- `list`: The name of the list. Its elements have an id and a displayName.
- `index`: The element to copy.
- `displayName`: What the copy is called in game. Its id is made from it.
- Returns: The position of the copy, at the end of the list.

## ItemEditorWindow

```csharp
public class ItemEditorWindow : EditorWindow
```

Source: [ItemEditorWindow.cs](../../Assets/CatQuarium/Scripts/Editor/Items/ItemEditorWindow.cs)

Every item in the game in one window: prices to compare and change down the list, and the selected item's settings and model beside it.

**Methods**

```csharp
public static void Open()
```

```csharp
public void ShowItem(int category, int item)
```

Shows a tab, by position, and one of its items.

## ItemEntry

```csharp
public class ItemEntry
```

Source: [ItemEntry.cs](../../Assets/CatQuarium/Scripts/Editor/Items/ItemEntry.cs)

One thing the item editor lists: a whole asset, such as a product, or one element of a list inside an asset, such as an upgrade tier.

**Fields**

```csharp
public Object Asset
```

The asset holding it.

```csharp
public string Element
```

The path to its element within the asset, or empty if it is the whole asset.

```csharp
public string Group
```

Shown above it in the list, or null.

**Properties**

```csharp
public bool IsElement { get; }
```

**Methods**

```csharp
public SerializedProperty Find(SerializedObject asset, string field)
```

A field of the item, or null if it has none of that name.

```csharp
public string NameIn(SerializedObject asset)
```

What the item is called in game.

## PrefabParts

```csharp
public static class PrefabParts
```

Source: [PrefabParts.cs](../../Assets/CatQuarium/Scripts/Editor/Items/PrefabParts.cs)

The meshes and materials inside a prefab, read and changed without opening it.

**Methods**

```csharp
public static MeshFilter[] Of(GameObject prefab)
```

Every mesh in the prefab, in an order the setters understand.

```csharp
public static void SetMesh(GameObject prefab, int part, Mesh mesh)
```

```csharp
public static void SetMaterial(GameObject prefab, int part, int slot, Material material)
```
