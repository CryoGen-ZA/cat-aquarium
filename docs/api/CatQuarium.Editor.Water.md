# CatQuarium.Editor.Water

[API index](README.md)

## FlowMapAsset

```csharp
public static class FlowMapAsset
```

Source: [FlowMapAsset.cs](../../Assets/CatQuarium/Scripts/Editor/Water/FlowMapAsset.cs)

Reads and writes the reserve flow map PNG with the import settings the water shader needs.

**Fields**

```csharp
public const string Path = "Assets/CatQuarium/Content/Environment/World/Water/ReserveFlowMap.png"
```

**Methods**

```csharp
public static Color32[] Load()
```

Pixels of the flow map, or a blank map if the file does not exist yet.

```csharp
public static Texture2D Save(Color32[] pixels)
```

Writes the pixels to the PNG, (re)imports it and returns the texture asset.

## FlowMapBaker

```csharp
public static class FlowMapBaker
```

Source: [FlowMapBaker.cs](../../Assets/CatQuarium/Scripts/Editor/Water/FlowMapBaker.cs)

Bakes the reserve flow map from the `WaterFlowSpline` objects in the open scene: flow runs along each spline, its speed follows the slope of the water surface underneath, steep drops leave foam that trails off downstream, and a spline's last stretch can spread out and fade for an estuary.

**Methods**

```csharp
public static string Bake()
```

Bakes every flow spline in the open scene into the flow map asset. Returns a short report.

## FlowMapCodec

```csharp
public static class FlowMapCodec
```

Source: [FlowMapCodec.cs](../../Assets/CatQuarium/Scripts/Editor/Water/FlowMapCodec.cs)

The flow map's pixel format, shared by the baker, the painter and the shader. R,G = world-space flow direction (x, z) times speed (0..1), stored as 0.5 + v / 2. B = painted foam. A = 255.

**Fields**

```csharp
public const int Resolution = 1024
```

Resolution of the flow map; it covers the whole terrain square.

```csharp
public const float WorldSize = 600f
```

World size covered by the map (m).

**Methods**

```csharp
public static Color32 Encode(Vector2 flow, float foam)
```

```csharp
public static Vector2 DecodeFlow(Color32 c)
```

```csharp
public static float DecodeFoam(Color32 c)
```

```csharp
public static Color32[] Blank()
```

A map with no flow and no foam.

```csharp
public static Vector2 PixelToWorld(int x, int y)
```

```csharp
public static Vector2 WorldToPixel(Vector2 world)
```

## FlowMapPainter

```csharp
public class FlowMapPainter : EditorWindow
```

Source: [FlowMapPainter.cs](../../Assets/CatQuarium/Scripts/Editor/Water/FlowMapPainter.cs)

Scene-view brush for the reserve flow map. Drag over the water to push the current in the direction of the stroke, or switch the brush to change speed, add and remove foam, smooth or clear the flow. The water materials update live; the PNG is written when the mouse is released.

## ReserveWalkability

```csharp
public sealed class ReserveWalkability
```

Source: [ReserveWalkability.cs](../../Assets/CatQuarium/Scripts/Editor/Water/ReserveWalkability.cs)

A coarse grid model of where a player on foot can go in the nature reserve, built from the saved terrain and water meshes: the walking rules (slope, wading depth, tree and rock colliders) are the character's, so a search over it says whether a place can be reached without relying on any painted trail.

**Fields**

```csharp
public const float MaxSlopeDegrees = 45f
```

Steepest slope the character walks (degrees).

```csharp
public const float MaxWade = 0.8f
```

Deepest water the character wades (m).

```csharp
public const float WadeMargin = 0.1f
```

Wading depth kept in hand (m): the grid is coarse, so a cell's depth can read a little low.

```csharp
public const float PlayerRadius = 0.4f
```

Clearance kept from a collider's edge (m), about the character's radius.

**Properties**

```csharp
public int Size { get; }
```

Cells along each side.

```csharp
public float Cell { get; }
```

Cell size (m).

**Methods**

```csharp
public static ReserveWalkability Load()
```

Builds the model from the project's saved terrain, tree instances and water meshes.

```csharp
public Vector2Int CellOf(float x, float z)
```

The cell holding a world position (x, z).

```csharp
public Vector2 WorldOf(Vector2Int c)
```

The world position (x, z) of a cell's centre.

```csharp
public float Ground(Vector2Int c)
```

Ground height of a cell (m).

```csharp
public float Depth(Vector2Int c)
```

How deep the water is over a cell (m), zero when dry.

```csharp
public float Surface(Vector2Int c, Body body)
```

Height of one body's water surface over a cell (m), NaN where the body has none.

```csharp
public float Depth(Vector2Int c, Body body)
```

How deep one body's water is over a cell (m), zero when dry.

```csharp
public bool IsBlocked(Vector2Int c)
```

True when something solid (tree trunk, rock) stands on the cell.

```csharp
public bool IsWalkable(Vector2Int c)
```

True when the character can stand on the cell: no collider and water no deeper than it wades (less the margin).

```csharp
public float SlopeBetween(Vector2Int a, Vector2Int b)
```

Slope between two neighbouring cells (degrees).

```csharp
public bool[,] Flood(IEnumerable<Vector2Int> starts, Func<Vector2Int, bool> allow = null)
```

Cells reachable from the start cells by walking. `allow` narrows where the walk may go.

```csharp
public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, Func<Vector2Int, bool> allow = null)
```

A walk from one cell to another as the cells passed through (fewest steps), or null when there is none.

```csharp
public bool TryNearestWalkable(float x, float z, float radius, out Vector2Int found, Func<Vector2Int, bool> allow = null)
```

The walkable cell nearest a world position within a radius (m), optionally one the filter accepts.

```csharp
public bool[,] Shore(Body body, float distance)
```

Dry, walkable cells within a distance of a body's water (m), plus the shallows themselves.

## ReserveWalkability.Body

```csharp
public enum Body
```

Source: [ReserveWalkability.cs](../../Assets/CatQuarium/Scripts/Editor/Water/ReserveWalkability.cs)

The water bodies of the reserve.

**Values**

```csharp
Reservoir
```

```csharp
River
```

```csharp
Ocean
```
