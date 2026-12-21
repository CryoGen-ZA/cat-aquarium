# CatQuarium.Editor

[API index](README.md)

## ContentAssets

```csharp
public static class ContentAssets
```

Source: [ContentAssets.cs](../../Assets/CatQuarium/Scripts/Editor/ContentAssets.cs)

Finds assets of the game by name, so that tools and tests need not know which folder each is kept in.

**Methods**

```csharp
public static T Find<T>(string name) where T : Object
```

- Returns: The asset of this type with exactly this file name, or null.

## MeshLodAudit

```csharp
public static class MeshLodAudit
```

Source: [MeshLodAudit.cs](../../Assets/CatQuarium/Scripts/Editor/MeshLodAudit.cs)

**Methods**

```csharp
public static void Run()
```

## RoadLine

```csharp
public class RoadLine
```

Source: [RoadLine.cs](../../Assets/CatQuarium/Scripts/Editor/RoadLine.cs)

The middle of a road as a run of points, measured along from its start.

**Constructors**

```csharp
public RoadLine(IReadOnlyList<Vector3> points, float width)
```

**Properties**

```csharp
public float Width { get; }
```

```csharp
public float Length { get; }
```

**Methods**

```csharp
public Vector3 At(float distance, float across = 0f)
```

The point a distance along, moved sideways. Positive is to the right.

```csharp
public Vector3 DirectionAt(float distance)
```

Level, and of length one.

```csharp
public float Clearance(Vector3 position)
```

How far a point is outside the road's edges and ends, seen from above. Negative on the road. Points well away from it all give the same large value.

## RoadMesh

```csharp
public class RoadMesh
```

Source: [RoadMesh.cs](../../Assets/CatQuarium/Scripts/Editor/RoadMesh.cs)

The shapes making up one road: flat strips along its line, cut away where other roads cross it.

**Fields**

```csharp
public const float CrossingLength = 3f
```

```csharp
public const float DefaultPavementHeight = 0.12f
```

**Constructors**

```csharp
public RoadMesh(RoadLine line, IReadOnlyList<RoadLine> others, Func<Vector3, float> ground)
```

- `others`: The other roads, whose carriageways cut this one's pavements and centre line.
- `ground`: The height to lie on at a point of the line or beside it.

**Properties**

```csharp
public Strips Surface { get; }
```

```csharp
public Strips Pavements { get; }
```

```csharp
public Strips Kerbs { get; }
```

The sides of the pavements, down to the ground. Each face is flat, so the edges stay crisp.

```csharp
public Strips KerbTrim { get; }
```

Segmented caps along the carriageway, separate from the walkable pavement and its collider.

```csharp
public Strips Markings { get; }
```

```csharp
public List<(Vector3 From, Vector3 To)> RoadAreas { get; }
```

The stretches people should keep off: where each starts and ends.

**Methods**

```csharp
public void AddSurface(bool path = false)
```

- `path`: Paths lie just under roads, so that a road runs over a path that meets it.

```csharp
public void AddPavements(float width, float height = DefaultPavementHeight)
```

- `height`: How far the pavement stands above the ground. Its sides are added as kerbs.

```csharp
public void AddMarkings(bool centreLine, IReadOnlyList<float> crossings)
```

Crossings and the line between them.

- `crossings`: How far along each crossing's middle is.

```csharp
public void AddRoadAreas(IReadOnlyList<float> crossings)
```

The whole carriageway apart from the crossings.

## RoadMesh.Strips

```csharp
public class Strips
```

Source: [RoadMesh.cs](../../Assets/CatQuarium/Scripts/Editor/RoadMesh.cs)

**Constructors**

```csharp
public Strips(bool share = true)
```

**Properties**

```csharp
public List<Vector3> Vertices { get; }
```

```csharp
public List<int> Triangles { get; }
```

```csharp
public List<Vector2> Uvs { get; }
```

Texture coordinates, only when the shapes bring their own. Otherwise the plan position is used.

## TownBuilder

```csharp
public static partial class TownBuilder
```

Source: [TownBuilder.cs](../../Assets/CatQuarium/Scripts/Editor/TownBuilder.cs), [TownInteriors.cs](../../Assets/CatQuarium/Scripts/Editor/TownInteriors.cs)

Rebuilds the town's buildings and street furniture as ProBuilder meshes, keeping footprints, names and colliders. Run from Cat-Quarium &gt; Rebuild Town; safe to repeat (it skips what already has a Kit mesh), except the Fish Shop facade.

**Methods**

```csharp
public static string Shop(string path)
```

```csharp
public static string Building(string path)
```

```csharp
public static string Houses()
```

```csharp
public static string Building(Transform b)
```

```csharp
public static string Furniture()
```

```csharp
public static string FishShopFacade()
```

```csharp
public static string FishShopInterior()
```

```csharp
public static string Interiors()
```

## TownPrefabs

```csharp
public static class TownPrefabs
```

Source: [TownPrefabs.cs](../../Assets/CatQuarium/Scripts/Editor/TownPrefabs.cs)

Turns the town's shops and houses into prefabs, so a building is edited in one place. The Fish Shop stays a scene object. Run from Cat-Quarium &gt; Convert Buildings To Prefabs; safe to repeat (a building that is already a prefab instance is left alone). Each prefab holds the building's meshes, its door's delivery stop, and for a shop its interior.

**Methods**

```csharp
public static string Convert()
```
