# CatQuarium.Environment.World

[API index](README.md)

## Road

```csharp
public class Road : MonoBehaviour
```

Source: [Road.cs](../../Assets/CatQuarium/Scripts/Environment/World/Road.cs)

A road or path drawn along the splines beside it. The Editor makes its meshes, which are saved in the scene. Distances are in metres.

**Properties**

```csharp
public RoadKind Kind { get; }
```

```csharp
public float Width { get; }
```

```csharp
public float PavementWidth { get; }
```

```csharp
public float PavementHeight { get; }
```

```csharp
public bool CentreLine { get; }
```

```csharp
public float[] Crossings { get; }
```

```csharp
public bool FollowTerrain { get; }
```

```csharp
public float HeightOffset { get; }
```

```csharp
public Material Surface { get; }
```

```csharp
public Material Pavement { get; }
```

```csharp
public Material Paint { get; }
```

## RoadKind

```csharp
public enum RoadKind
```

Source: [RoadKind.cs](../../Assets/CatQuarium/Scripts/Environment/World/RoadKind.cs)

**Values**

```csharp
Road
```

```csharp
Path
```

A plain strip: no pavements or markings, and nobody avoids walking on it.

## StreetLamps

```csharp
public class StreetLamps : MonoBehaviour
```

Source: [StreetLamps.cs](../../Assets/CatQuarium/Scripts/Environment/World/StreetLamps.cs)

Switches outdoor lighting at night. Each machine follows the shared clock.

**Methods**

```csharp
public void Switch(bool on)
```

Switches lamps, opaque window glow and night effects together. The lighting bake also uses this.

## WaterBody

```csharp
public class WaterBody : MonoBehaviour
```

Source: [WaterBody.cs](../../Assets/CatQuarium/Scripts/Environment/World/WaterBody.cs)

Marks a water surface collider on the Water layer with the kind of water it is.

**Properties**

```csharp
public WaterType Type { get; }
```

## WaterFlowSpline

```csharp
public class WaterFlowSpline : MonoBehaviour
```

Source: [WaterFlowSpline.cs](../../Assets/CatQuarium/Scripts/Environment/World/WaterFlowSpline.cs)

Authoring data for the flow-map baker: a spline that follows a stretch of moving water, downstream first. Lives under an EditorOnly object, so it never ships in a build. Use Cat-Quarium &gt; Water &gt; Bake Flow Map to turn all of them into the flow map, then fine-tune the result with the Flow Map Painter.

**Properties**

```csharp
public float HalfWidth { get; }
```

```csharp
public float EdgeFade { get; }
```

```csharp
public bool AutoSpeed { get; }
```

```csharp
public float Speed { get; }
```

```csharp
public float MinSpeed { get; }
```

```csharp
public float MaxSpeed { get; }
```

```csharp
public float EndFade { get; }
```

```csharp
public float FoamScale { get; }
```

**Methods**

```csharp
public void Configure(float halfWidthMeters, float edgeFadeMeters, bool auto, float fixedSpeed, float min, float max, float endFadeMeters, float foam)
```

Sets every value; used by tools that create flow splines.

## WaterProbe

```csharp
public static class WaterProbe
```

Source: [WaterProbe.cs](../../Assets/CatQuarium/Scripts/Environment/World/WaterProbe.cs)

Measures how deep the water is at a point.

**Methods**

```csharp
public static float Depth(Vector3 position, int groundMask, int waterMask)
```

Depth of water above the ground below a point; zero or less where it is dry.

## WaterQuality

```csharp
public static class WaterQuality
```

Source: [WaterQuality.cs](../../Assets/CatQuarium/Scripts/Environment/World/WaterQuality.cs)

Switches the water shader to its flat fallback when the active pipeline asset has no camera depth or opaque texture (the Mobile quality level), so the depth fade and refraction never read an unbound texture.

**Methods**

```csharp
public static void Apply()
```

Re-evaluates the keyword. Called once at start-up; call it again after changing the quality level.

## WaterType

```csharp
public enum WaterType
```

Source: [WaterType.cs](../../Assets/CatQuarium/Scripts/Environment/World/WaterType.cs)

Kinds of water.

**Values**

```csharp
Ocean = 1
```

```csharp
River = 2
```

```csharp
Lake = 4
```
