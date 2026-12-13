# CatQuarium.Shop.Cleaning

[API index](README.md)

## DirtHud

```csharp
public class DirtHud : MonoBehaviour
```

Source: [DirtHud.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DirtHud.cs)

Warns on screen when the shop floor is dirty enough to matter.

## DirtLevel

```csharp
public enum DirtLevel
```

Source: [DirtSpotData.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DirtSpotData.cs)

How dirty the floor is overall.

**Values**

```csharp
Clean
```

```csharp
Dirty
```

```csharp
Filthy
```

## DirtSO

```csharp
public class DirtSO : ScriptableObject
```

Source: [DirtSO.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DirtSO.cs)

How customers dirty the shop floor, how it is cleaned and what dirt does.

**Properties**

```csharp
public float StepMetres { get; }
```

```csharp
public float SpotChance { get; }
```

```csharp
public float MergeDistance { get; }
```

```csharp
public int MostPerSpot { get; }
```

```csharp
public int MostSpots { get; }
```

```csharp
public float DirtyPatience { get; }
```

```csharp
public float MopSeconds { get; }
```

```csharp
public EquipmentSO Mop { get; }
```

**Methods**

```csharp
public DirtLevel LevelOf(int total)
```

How dirty a floor with this much on it is.

```csharp
public static int IndexNear(IReadOnlyList<DirtSpotData> spots, Vector3 point, float distance)
```

The first patch within a distance of a point, or -1.

```csharp
public static bool IsUnder(Vector3 point, Vector3 size, Vector3 position, Quaternion rotation)
```

Whether a point on the floor lies under something standing there.

- `point`: The point.
- `size`: Width, height and depth of the thing.
- `position`: The middle of its base.
- `rotation`: How it is turned.

## DirtSpot

```csharp
public class DirtSpot : MonoBehaviour, IInteractable
```

Source: [DirtSpot.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DirtSpot.cs)

One machine's picture of a patch of dirt, which can be aimed at and mopped.

**Properties**

```csharp
public int Id { get; }
```

**Methods**

```csharp
public void SetProgress(float progress)
```

Shrinks the patch as it is mopped, from 0 (untouched) to 1. What can be aimed at stays the same size, or it would shrink out from under the crosshair and stop the mopping.

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

## DirtSpotData

```csharp
public struct DirtSpotData
```

Source: [DirtSpotData.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DirtSpotData.cs)

One patch of dirt on the shop floor, as every machine knows it.

**Fields**

```csharp
public int Id
```

Names the patch in requests, since positions in the list move as others are mopped.

```csharp
public Vector3 Position
```

```csharp
public float Yaw
```

```csharp
public int Amount
```

How much has built up here, from 1.

## DirtTracker

```csharp
public class DirtTracker : MonoBehaviour
```

Source: [DirtTracker.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DirtTracker.cs)

A customer's muddy paws: now and then, as it walks around indoors, it leaves some dirt behind. Host only.

## PlayerMop

```csharp
public class PlayerMop : NetworkBehaviour
```

Source: [PlayerMop.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/PlayerMop.cs)

A player mopping: the owner holds the button on a patch, then the host checks and removes it.

**Methods**

```csharp
public override void OnStartNetwork()
```

```csharp
public void Begin(DirtSpot spot)
```

Starts on a patch, if a mop is in the paws. Carries on while the button is held and aimed there.

**Network calls**

```csharp
[ServerRpc]
private void RequestMop(int id)
```

## ShopDirt

```csharp
public class ShopDirt : NetworkBehaviour
```

Source: [ShopDirt.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/ShopDirt.cs)

The dirt on the shop floor, shared by everyone. The host adds and removes it; each machine draws its own.

**Properties**

```csharp
public DirtSO Config { get; }
```

```csharp
public int SpotCount { get; }
```

```csharp
public int Total { get; }
```

Everything on the floor, counting what has built up in one place.

```csharp
public DirtLevel Level { get; }
```

**Methods**

```csharp
public override void OnStartNetwork()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public bool IsInShop(Vector3 position)
```

Whether a position is on the shop floor.

```csharp
public DirtSpotData GetSpot(int index)
```

```csharp
public bool AnyUnder(Vector3 size, Vector3 position, Quaternion rotation)
```

Whether any dirt lies where something of this size would stand.

```csharp
public void Add(Vector3 point, float yaw)
```

Leaves dirt on the floor under a point. Host only; ignored outside the shop.

```csharp
public void Restore(Vector3 position, float yaw, int amount)
```

Puts back saved dirt. Host only.

```csharp
public void Remove(int id)
```

Mops up one patch. Host only.

```csharp
public void Clear()
```

Mops up everything. Host only.

```csharp
public bool TryFind(int id, out DirtSpotData found)
```

Looks up a patch by its id.
