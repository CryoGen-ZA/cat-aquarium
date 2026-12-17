# CatQuarium.Environment.Sky

[API index](README.md)

## CloudStyle

```csharp
public enum CloudStyle
```

Source: [CloudStyle.cs](../../Assets/CatQuarium/Scripts/Environment/Sky/CloudStyle.cs)

How the clouds are drawn.

**Values**

```csharp
Realistic
```

Soft cumulus, lit from within, with a bright rim toward the sun.

```csharp
Stylized
```

Chunky clouds with flat bands of light.

## SkyDetail

```csharp
public class SkyDetail
```

Source: [SkyDetail.cs](../../Assets/CatQuarium/Scripts/Environment/Sky/SkyDetail.cs)

How many samples the sky takes. Fewer is faster and rougher.

**Constructors**

```csharp
public SkyDetail(int airSteps, int airLightSteps, int cloudSteps, int cloudLightSteps)
```

**Properties**

```csharp
public int AirSteps { get; }
```

```csharp
public int AirLightSteps { get; }
```

```csharp
public int CloudSteps { get; }
```

```csharp
public int CloudLightSteps { get; }
```

## SkyRenderer

```csharp
public sealed class SkyRenderer : IDisposable
```

Source: [SkyRenderer.cs](../../Assets/CatQuarium/Scripts/Environment/Sky/SkyRenderer.cs)

Drives the scene's sky material: where the sun and moon are, the clouds' drift and style, and the haze, which is also set as the scene's fog.

Works on a copy of the material, so nothing stays changed after Play. Dispose it to put the scene back as it was.

**Constructors**

```csharp
public SkyRenderer(SkySO config, Material source)
```

Sets the scene's skybox to a copy of `source`, which must use the CatQuarium/Sky shader.

**Properties**

```csharp
public CloudStyle CloudStyle { get; set; }
```

How the clouds are drawn. Starts as the config's style and can be changed while playing.

**Methods**

```csharp
public static float Twilight(float sunPitch)
```

How much dusk or dawn colours the sky, from 0 (full day or night) to 1 (the sun on the horizon).

```csharp
public static float Scroll(double metres, float tileSize)
```

How far wind has carried a noise texture, as a fraction of one tile, from 0 to 1.

```csharp
public void Apply(float progress, float sunPitch, Vector3 towardSun, Vector3 towardMoon, Color moonLight, Color ambient)
```

Lights the sky for a point in the day.

- `progress`: Where the day is, from 0 to 1.
- `sunPitch`: Degrees the sun is above the horizon, which may be negative.
- `towardSun`: Unit direction to the sun, even while it is below the horizon.
- `towardMoon`: Unit direction to the moon.
- `moonLight`: The moon's light, black while it is down.
- `ambient`: The scene's ambient sky colour.

```csharp
public void Dispose()
```

Puts the skybox and fog back as they were.

## SkySO

```csharp
public class SkySO : ScriptableObject
```

Source: [SkySO.cs](../../Assets/CatQuarium/Scripts/Environment/Sky/SkySO.cs)

How the sky looks: its air, the haze on the horizon and its clouds. Where the sun is comes from the day cycle.

**Properties**

```csharp
public float RayleighScale { get; }
```

```csharp
public float MieScale { get; }
```

```csharp
public float OzoneScale { get; }
```

```csharp
public float MieAnisotropy { get; }
```

```csharp
public float SunPower { get; }
```

```csharp
public float SunReddening { get; }
```

```csharp
public float AfterGlow { get; }
```

```csharp
public float SunDiscSize { get; }
```

```csharp
public float SunDiscBrightness { get; }
```

```csharp
public Color NightSky { get; }
```

```csharp
public Gradient HazeColour { get; }
```

```csharp
public float HazeDensity { get; }
```

```csharp
public CloudStyle CloudStyle { get; }
```

```csharp
public float Coverage { get; }
```

```csharp
public float BaseAltitude { get; }
```

```csharp
public float TopAltitude { get; }
```

```csharp
public float Range { get; }
```

```csharp
public float WindSpeed { get; }
```

```csharp
public float WindHeading { get; }
```

```csharp
public float Density { get; }
```

```csharp
public float ShapeSize { get; }
```

```csharp
public float DetailSize { get; }
```

```csharp
public float DetailErosion { get; }
```

```csharp
public float SilverLining { get; }
```

```csharp
public float DarkEdges { get; }
```

```csharp
public float StylizedDensity { get; }
```

```csharp
public float StylizedSoftness { get; }
```

```csharp
public float Sunlight { get; }
```

```csharp
public float SkyLight { get; }
```

```csharp
public float Moonlight { get; }
```

```csharp
public SkyDetail Low { get; }
```

```csharp
public SkyDetail High { get; }
```

```csharp
public int ReflectionSize { get; }
```
