# CatQuarium.Environment.Npc

[API index](README.md)

## TownNpc

```csharp
public class TownNpc : NetworkBehaviour
```

Source: [TownNpc.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/TownNpc.cs)

A cat that walks to a spot in the town, pauses, and picks another. It never goes into the shop. The host moves it; its agent stays off on other machines, which receive its position.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public static Vector3 PointInCircle(Vector3 centre, float radius, float angle, float reach)
```

A point on a flat circle, spread evenly over its area.

- `angle`: Fraction of a full turn, from 0 to 1.
- `reach`: From 0 to 1.

## TownNpcSO

```csharp
public class TownNpcSO : ScriptableObject
```

Source: [TownNpcSO.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/TownNpcSO.cs)

The townsfolk and how they wander. Distances are in metres.

**Properties**

```csharp
public float WalkSpeed { get; }
```

```csharp
public Vector2 PauseSeconds { get; }
```

```csharp
public float WanderRadius { get; }
```
