# CatQuarium.Shop.Building

[API index](README.md)

## BuildArea

```csharp
public class BuildArea : MonoBehaviour
```

Source: [BuildArea.cs](../../Assets/CatQuarium/Scripts/Shop/Building/BuildArea.cs)

An indoor floor where players can place things. The transform sits at the middle of the main floor. Further sections of floor open as `OpenLevel` rises.

**Properties**

```csharp
public int OpenLevel { get; set; }
```

Which sections are open.

**Methods**

```csharp
public bool Contains(Vector3 position)
```

Whether a position is inside the room.

```csharp
public void KeepBare(Transform wall)
```

Stops anything being hung on a wall, such as one that may later be taken down.

```csharp
public bool CanHangOn(Collider surface)
```

Whether things may be hung on a surface.

```csharp
public bool CoversWindow(Bounds space)
```

Whether any of a box of space takes in a window.

```csharp
public Vector3 PointAt(Vector2 fraction)
```

A world position on the open floor. The first fraction, 0 to 1, runs across the width of one open part after another, by their sizes; the second across the depth.

```csharp
public bool TryPlace(Vector3 wanted, Vector3 size, float yaw, out Vector3 position, out Quaternion rotation)
```

Checks a wanted position and turn on the floor. Nothing snaps: the thing goes exactly where aimed.

- `wanted`: World position.
- `size`: Size of the thing being placed.
- `yaw`: Turn relative to the room, in degrees.
- `position`: World position on the floor.
- `rotation`: World rotation.
- Returns: True if all of it is on the open floor and it covers no doorway.

## BuildArea.Section

```csharp
public struct Section
```

Source: [BuildArea.cs](../../Assets/CatQuarium/Scripts/Shop/Building/BuildArea.cs)

More floor, in the same coordinates as the main floor, usable from a level up.

**Fields**

```csharp
public Rect Area
```

```csharp
public int Level
```

## BuildCatalogSO

```csharp
public class BuildCatalogSO : ScriptableObject
```

Source: [BuildCatalogSO.cs](../../Assets/CatQuarium/Scripts/Shop/Building/BuildCatalogSO.cs)

Everything in the build menu, in menu order.

**Properties**

```csharp
public IReadOnlyList<PlaceableSO> Items { get; }
```

```csharp
public float Reach { get; }
```

**Methods**

```csharp
public bool IsWithinReach(Vector3 player, Vector3 target)
```

The host's check on a request: whether a player standing at one point could have reached another.

## BuildMenuPanel

```csharp
public class BuildMenuPanel : TabbedMenu
```

Source: [BuildMenuPanel.cs](../../Assets/CatQuarium/Scripts/Shop/Building/BuildMenuPanel.cs)

Screen showing everything that can be built, a tab for each category, and a tab to start selling.

**Properties**

```csharp
protected override string PanelName { get; }
```

```csharp
protected override string TabViewName { get; }
```

```csharp
protected override int TabCount { get; }
```

```csharp
protected override bool CanOpen { get; }
```

**Methods**

```csharp
protected override void SetUpTabs(TabView tabs)
```

```csharp
protected override void OnOpened()
```

```csharp
protected override void OnTabShown(int tab)
```

## ClearSpace

```csharp
public static class ClearSpace
```

Source: [ClearSpace.cs](../../Assets/CatQuarium/Scripts/Shop/Building/ClearSpace.cs)

Where things may be set down.

**Methods**

```csharp
public static bool IsRestingSurface(RaycastHit hit, bool allowReserved = false)
```

Whether a surface can be set down on: flat floor, ground or fixed furniture. Not a placed object, since whatever rested on it would float once that was picked up.

- `hit`: Where the surface was hit.
- `allowReserved`: Whether a `ReservedSpot` counts.

```csharp
public static bool TryFindRestingPlace(Vector3 point, out Vector3 resting)
```

Checks a point sent by a client, returning where on the open surface there it lands.

```csharp
public static bool TryFindRestingPlace(Vector3 point, ref float yaw, out Vector3 resting)
```

As `TryFindRestingPlace(Vector3, out Vector3)`, for something reserved spots accept.

- `point`: The point sent by the client.
- `yaw`: How the thing is turned. Replaced by the spot's own on a reserved spot.
- `resting`: Where it lands: the middle of a reserved spot, otherwise under the point.

```csharp
public static bool IsClear(Vector3 size, Vector3 position, Quaternion rotation)
```

Whether there is room for something to stand somewhere.

- `size`: Width, height and depth of the thing.
- `position`: Where the middle of its base would be.
- `rotation`: How it would be turned.

## FreePickUp

```csharp
public class FreePickUp : MonoBehaviour, IPickUpRule
```

Source: [FreePickUp.cs](../../Assets/CatQuarium/Scripts/Shop/Building/FreePickUp.cs)

For placed objects that hold nothing, so can always be picked up.

**Properties**

```csharp
public bool CanPickUp { get; }
```

## FreePlace

```csharp
public static class FreePlace
```

Source: [FreePlace.cs](../../Assets/CatQuarium/Scripts/Shop/Building/FreePlace.cs)

Footprint maths for placing things anywhere on a floor, at any angle.

**Methods**

```csharp
public static Vector2[] Corners(Vector2 centre, Vector2 footprint, float yaw)
```

The corners of a footprint on the floor plane.

- `centre`: Middle of the footprint, in floor coordinates.
- `footprint`: Width and depth before turning.
- `yaw`: Turn in degrees, the way a Unity Y rotation goes.

```csharp
public static bool Overlaps(IReadOnlyList<Vector2> corners, Rect area)
```

Whether a turned footprint and an upright rectangle share any area (edges only touching does not count).

## IPickUpRule

```csharp
public interface IPickUpRule
```

Source: [IPickUpRule.cs](../../Assets/CatQuarium/Scripts/Shop/Building/IPickUpRule.cs)

Lets a placed object say whether it can be sold or moved at the moment.

**Properties**

```csharp
bool CanPickUp { get; }
```

Whether it can be sold.

```csharp
bool CanMove { get; }
```

Whether it can be moved, along with whatever it holds.

## PlaceableCategory

```csharp
public enum PlaceableCategory
```

Source: [PlaceableCategory.cs](../../Assets/CatQuarium/Scripts/Shop/Building/PlaceableCategory.cs)

The headings of the build menu, in the order shown.

**Values**

```csharp
Shelves
```

```csharp
Tanks
```

```csharp
Counters
```

```csharp
Decoration
```

## PlaceableSO

```csharp
public class PlaceableSO : ScriptableObject
```

Source: [PlaceableSO.cs](../../Assets/CatQuarium/Scripts/Shop/Building/PlaceableSO.cs)

Something a player can place from the build menu.

**Properties**

```csharp
public string DisplayName { get; }
```

```csharp
public Sprite Icon { get; }
```

```csharp
public PlaceableCategory Category { get; }
```

```csharp
public Vector3 Size { get; }
```

```csharp
public NetworkObject Prefab { get; }
```

```csharp
public RunningCosts RunningCosts { get; }
```

```csharp
public float DecorationPercent { get; }
```

```csharp
public int Price { get; }
```

What it costs to build, in cents.

```csharp
public virtual bool GoesInShelfSlot { get; }
```

True if it goes in a shelf slot rather than on the floor.

```csharp
public virtual bool GoesOnWall { get; }
```

True if it hangs on a wall rather than standing on the floor.

**Methods**

```csharp
protected virtual void OnValidate()
```

## PlacedItem

```csharp
public class PlacedItem : MonoBehaviour
```

Source: [PlacedItem.cs](../../Assets/CatQuarium/Scripts/Shop/Building/PlacedItem.cs)

Lets a placed object say which item of the build menu it is.

**Properties**

```csharp
public static IReadOnlyList<PlacedItem> All { get; }
```

Every enabled one, including any that are not in the game: check `IsInGame`.

```csharp
public PlaceableSO Item { get; }
```

```csharp
public bool IsInGame { get; }
```

False for one being previewed or on its way out.

## PlacementPreview

```csharp
public class PlacementPreview : MonoBehaviour
```

Source: [PlacementPreview.cs](../../Assets/CatQuarium/Scripts/Shop/Building/PlacementPreview.cs)

A see-through copy of what is about to be placed, coloured by whether it may go there, with an arrow along its forward direction.

Only the meshes of an item's prefab are copied: no colliders, scripts or networking.

**Methods**

```csharp
public void Show(PlaceableSO item, Vector3 position, Quaternion rotation, bool allowed, bool showArrow)
```

Shows an item where it would go.

- `item`: What would be placed.
- `position`: Where the middle of its base would be.
- `rotation`: How it would be turned.
- `allowed`: Whether it may go there.
- `showArrow`: Whether to point out which way it faces.

```csharp
public void Hide()
```

## PlayerBuilder

```csharp
public class PlayerBuilder : NetworkBehaviour
```

Source: [PlayerBuilder.cs](../../Assets/CatQuarium/Scripts/Shop/Building/PlayerBuilder.cs)

A player's building: placing what was chosen in the build menu, moving what is already built and selling it. The owner aims; the host checks and carries out every change.

**Properties**

```csharp
public bool IsPlacing { get; }
```

Whether the paws are busy building: placing, moving or selling.

```csharp
public bool CanOpenMenu { get; }
```

True where building is possible: inside the shop with paws not busy with anything else.

```csharp
public int Balance { get; }
```

The shop's money in cents, which building is paid from.

```csharp
public int BilledHoursPerDay { get; }
```

How many hours a day's running costs are billed as.

**Methods**

```csharp
public bool CanAfford(PlaceableSO item)
```

Whether there is money enough to build an item.

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public void StartPlacing(int item)
```

Starts placing an item from the catalog, if building is possible here.

```csharp
public void StartSelling()
```

Starts sell mode, if building is possible here.

```csharp
public void StopPlacing()
```

Ends placing, moving or selling. An item being moved stays where it was.

**Network calls**

```csharp
[ServerRpc]
private void RequestPlaceOnFloor(int index, Vector3 point, float yaw)
```

```csharp
[ServerRpc]
private void RequestPlaceOnWall(int index, Vector3 point, Vector3 normal)
```

```csharp
[ServerRpc]
private void RequestPlaceInSlot(int index, TankShelf shelf, int slot)
```

```csharp
[ServerRpc]
private void RequestMoveOnFloor(NetworkObject placed, Vector3 point, float yaw)
```

```csharp
[ServerRpc]
private void RequestMoveOnWall(NetworkObject placed, Vector3 point, Vector3 normal)
```

```csharp
[ServerRpc]
private void RequestMoveToSlot(NetworkObject placed, TankShelf shelf, int slot)
```

```csharp
[ObserversRpc]
private void ShowPose(NetworkObject placed, Vector3 position, Quaternion rotation)
```

```csharp
[ServerRpc]
private void RequestSell(NetworkObject placed)
```

## ReservedSpot

```csharp
public class ReservedSpot : MonoBehaviour
```

Source: [ReservedSpot.cs](../../Assets/CatQuarium/Scripts/Shop/Building/ReservedSpot.cs)

Marks a surface collider that takes one thing, set down at its middle and turned to match it. Only callers of `ClearSpace` that ask for reserved spots may use it.

## ShelfItem

```csharp
public class ShelfItem : MonoBehaviour
```

Source: [ShelfItem.cs](../../Assets/CatQuarium/Scripts/Shop/Building/ShelfItem.cs)

Remembers, on the host, which shelf an item stands on.

**Properties**

```csharp
public TankShelf Shelf { get; set; }
```

## ShelfSlot

```csharp
public class ShelfSlot : MonoBehaviour
```

Source: [ShelfSlot.cs](../../Assets/CatQuarium/Scripts/Shop/Building/ShelfSlot.cs)

The aimable spot of one shelf slot. Its transform is where the base of whatever goes there sits.

**Properties**

```csharp
public NetworkBehaviour Shelf { get; }
```

```csharp
public int Index { get; }
```

## TankShelf

```csharp
public class TankShelf : NetworkBehaviour, IPickUpRule
```

Source: [TankShelf.cs](../../Assets/CatQuarium/Scripts/Shop/Building/TankShelf.cs)

A shelf with a fixed set of slots, each holding one item.

**Properties**

```csharp
public int SlotCount { get; }
```

```csharp
public bool CanPickUp { get; }
```

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public bool IsFree(int slot)
```

```csharp
public NetworkObject GetItem(int slot)
```

What stands in a slot, or null.

```csharp
public Transform GetSlot(int slot)
```

```csharp
public void Occupy(int slot, ShelfItem item)
```

Puts a spawned item in a slot. Host only.

```csharp
public void Release(ShelfItem item)
```

Empties whichever slot holds an item. Host only.

## WallItemSO

```csharp
public class WallItemSO : PlaceableSO
```

Source: [WallItemSO.cs](../../Assets/CatQuarium/Scripts/Shop/Building/WallItemSO.cs)

Something hung on a wall, such as a poster. Its prefab's origin is the middle of its back, facing forward, and its size is width, height and how far it stands out.

**Properties**

```csharp
public override bool GoesOnWall { get; }
```

## WallPlace

```csharp
public static class WallPlace
```

Source: [WallPlace.cs](../../Assets/CatQuarium/Scripts/Shop/Building/WallPlace.cs)

Where things may be hung.

**Methods**

```csharp
public static bool TryPlace(BuildArea area, Vector3 size, Vector3 point, Vector3 normal, out Vector3 position, out Quaternion rotation)
```

Checks whether something can hang flat at a point on a wall inside the room.

- `area`: The room.
- `size`: Width, height and depth of the thing.
- `point`: Where the middle of its back would be.
- `normal`: Which way the surface there faces.
- `position`: Where it would hang.
- `rotation`: How it would be turned: facing out of the wall.
- Returns: True if there is bare wall behind all of it, nothing in front of it and no window under it.
