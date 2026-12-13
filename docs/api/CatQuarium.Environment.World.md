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
public bool CentreLine { get; }
```

```csharp
public float[] Crossings { get; }
```

```csharp
public bool FollowTerrain { get; }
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

Lights the town's street lamps at night. Each machine does its own from the shared clock.

**Methods**

```csharp
public void Switch(bool on)
```

Turns every lamp and bulb on or off. The lighting bake also uses this.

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
