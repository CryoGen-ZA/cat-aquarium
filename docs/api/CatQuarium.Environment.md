# CatQuarium.Environment

[API index](README.md)

## PipelineCapabilities

```csharp
public static class PipelineCapabilities
```

Source: [PipelineCapabilities.cs](../../Assets/CatQuarium/Scripts/Environment/PipelineCapabilities.cs)

What the active render pipeline asset provides, for shaders that have a cheaper fallback.

**Methods**

```csharp
public static bool HasDepthAndOpaqueTextures()
```

Whether the camera depth and opaque textures are on. The Mobile quality level has neither.
