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
public float SweepSeconds { get; }
```

```csharp
public EquipmentSO Broom { get; }
```

```csharp
public int DustpanCapacity { get; }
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

One machine's picture of a patch of dirt, which can be aimed at and swept.

**Properties**

```csharp
public int Id { get; }
```

**Methods**

```csharp
public void SetProgress(float progress)
```

Shrinks the patch as it is swept, from 0 (untouched) to 1. What can be aimed at stays the same size, or it would shrink out from under the crosshair and stop the sweeping.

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

## DustBin

```csharp
public class DustBin : MonoBehaviour, IInteractable
```

Source: [DustBin.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/DustBin.cs)

A bin that swept-up dirt goes in. The host checks that one is within reach in `PlayerDustpan.RequestEmpty`. Needs a solid collider so it can be aimed at.

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

## PlayerBroom

```csharp
public class PlayerBroom : NetworkBehaviour
```

Source: [PlayerBroom.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/PlayerBroom.cs)

A player sweeping: the owner holds the button on a patch, then the host checks it, takes it off the floor and puts it in the player's dustpan, which has to be emptied in the dustbin.

**Methods**

```csharp
public override void OnStartNetwork()
```

```csharp
public void Begin(DirtSpot spot)
```

Starts on a patch, if a broom is in the paws and the dustpan has room. Carries on while the button is held and aimed there.

**Network calls**

```csharp
[ServerRpc]
private void RequestSweep(int id)
```

## PlayerDustpan

```csharp
public class PlayerDustpan : NetworkBehaviour
```

Source: [PlayerDustpan.cs](../../Assets/CatQuarium/Scripts/Shop/Cleaning/PlayerDustpan.cs)

The dirt a player has swept up and not yet thrown out. Held in the paws' dustpan, whatever else they carry; it is emptied at a `DustBin`. Not saved: a player who leaves or reloads starts with an empty one.

**Properties**

```csharp
public int Load { get; }
```

How much dirt is in it, on any machine.

**Methods**

```csharp
public override void OnStartNetwork()
```

```csharp
public static bool CanTake(int load, int amount, int capacity)
```

Whether an amount of dirt fits in what is left of a dustpan.

```csharp
public bool HasRoomFor(int spot)
```

Whether the patch with this id would fit, on any machine.

```csharp
public bool TryAdd(int amount)
```

Adds dirt unless it does not fit. Host only.

**Network calls**

```csharp
[ServerRpc]
public void RequestEmpty()
```

Asks the host to empty the dustpan into a dustbin within reach.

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
