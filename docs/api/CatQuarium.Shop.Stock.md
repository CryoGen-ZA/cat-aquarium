# CatQuarium.Shop.Stock

[API index](README.md)

## CrateBin

```csharp
public class CrateBin : MonoBehaviour
```

Source: [CrateBin.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/CrateBin.cs)

A bin that takes empty crates. It only marks the spot: `PlayerCarrier` checks for it on the host. Needs a solid collider so a carrying player can aim at it.

## DeliveryArea

```csharp
public partial class DeliveryArea : MonoBehaviour
```

Source: [DeliveryArea.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/DeliveryArea.cs)

The backroom spots where ordered crates appear.

**Events**

```csharp
public static event Action Changed
```

Raised when a crate appears, moves or goes, which may free or fill a spot, or when any stock changes.

**Methods**

```csharp
public bool TryFindFreeSpot(Vector3 crateSize, out Transform free)
```

Finds an unobstructed spot for a crate.

## DeliveryStatus

```csharp
public enum DeliveryStatus
```

Source: [DeliveryStatus.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/DeliveryStatus.cs)

Where an order of stock has got to.

**Values**

```csharp
Idle
```

Nothing ordered, no truck.

```csharp
Waiting
```

Ordered, and the truck is about to set off.

```csharp
Arriving
```

The truck is on its way into the yard.

```csharp
Parked
```

The truck is in the yard, waiting to be unloaded.

```csharp
Leaving
```

Unloaded, and the truck is driving off.

## DeliveryTruck

```csharp
public class DeliveryTruck : NetworkBehaviour
```

Source: [DeliveryTruck.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/DeliveryTruck.cs)

A delivery truck. The host drives it in, reverses it into the yard, puts the ordered crates on its bed, and lets it go only once every crate has been taken off. Clients only see it move (a NetworkTransform).

**Properties**

```csharp
public DeliveryStatus State { get; }
```

```csharp
public IReadOnlyList<int> Orders { get; }
```

The products still to put on the truck (before it has parked).

```csharp
public int SpotCount { get; }
```

**Methods**

```csharp
public void Prepare(StockDelivery owner, ProductCatalogSO products, IEnumerable<int> orders, Vector3 start, Vector3 turn, Vector3 park, Quaternion parkFacing, Vector3 exit)
```

Sets up a truck, before it is spawned. Host only.

```csharp
public void PrepareParked(StockDelivery owner, ProductCatalogSO products, Vector3 turn, Vector3 park, Quaternion parkFacing, Vector3 exit)
```

Sets up a truck that is already parked, after loading a save: its crates are restored separately.

```csharp
public override void OnStartServer()
```

## PlayerCarrier

```csharp
public class PlayerCarrier : NetworkBehaviour, IInteractable
```

Source: [PlayerCarrier.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/PlayerCarrier.cs)

A player's handling of stock: ordering, carrying crates and filling shelves. The host checks every request.

**Properties**

```csharp
public StockCrate Held { get; }
```

```csharp
public Transform HoldPoint { get; }
```

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopServer()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void Gain(StockCrate crate)
```

Called by a crate that is now held by this player, on every machine.

```csharp
public void Lose(StockCrate crate)
```

Called by a crate this player no longer holds, on every machine.

```csharp
public static string OrderRefusal(bool hasSpot, int price, int balance)
```

Why a crate cannot be ordered, or null if it can.

- `hasSpot`: Whether the next truck has room for another crate.
- `price`: Cents the crate costs.
- `balance`: Cents held.

```csharp
public static bool IsUnlocked(ProductSO product)
```

Whether the shop's upgrades let it order a product.

**Network calls**

```csharp
[ServerRpc]
public void RequestOrder(int product)
```

Asks the host to order a crate of a product, paid for by the business. It comes on the next truck.

```csharp
[ServerRpc]
public void RequestPickUp(StockCrate crate)
```

Asks the host for a resting crate.

```csharp
[ServerRpc]
private void RequestPutDown(Vector3 point)
```

```csharp
[ServerRpc]
private void RequestLoad(Bicycle bicycle)
```

Puts the held parcel on a bicycle's passenger seat, if it is free and within reach.

```csharp
[ServerRpc]
private void RequestTrash()
```

Throws the held crate away, if it is empty and a bin is within reach.

```csharp
[ServerRpc]
private void RequestMove(ProductShelf shelf, int spot, bool toShelf)
```

## PriceSpot

```csharp
public class PriceSpot : MonoBehaviour, IInteractable
```

Source: [PriceSpot.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/PriceSpot.cs)

Lets a stocked product shelf spot be priced.

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

## ProductCatalogSO

```csharp
public class ProductCatalogSO : ScriptableObject
```

Source: [ProductCatalogSO.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/ProductCatalogSO.cs)

Every product, and the crates they arrive in. Products are referred to over the network by position.

**Properties**

```csharp
public IReadOnlyList<ProductSO> Products { get; }
```

```csharp
public float UnloadInterval { get; }
```

```csharp
public Vector3 CrateSize { get; }
```

```csharp
public NetworkObject CratePrefab { get; }
```

## ProductSO

```csharp
public class ProductSO : ScriptableObject, ISellable
```

Source: [ProductSO.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/ProductSO.cs)

Something the shop sells from its shelves.

**Fields**

```csharp
public const int MaxPerSpot = 8
```

The most items one shelf spot has room to show.

**Properties**

```csharp
public string DisplayName { get; }
```

```csharp
public Sprite Icon { get; }
```

```csharp
public int PerCrate { get; }
```

```csharp
public int PerSpot { get; }
```

```csharp
public int DefaultPrice { get; }
```

```csharp
public string PriceKey { get; }
```

```csharp
public int CratePrice { get; }
```

Cents a full crate costs.

```csharp
public int UnlockLevel { get; }
```

```csharp
public Color Colour { get; }
```

```csharp
public GameObject Visual { get; }
```

## ProductShelf

```csharp
public class ProductShelf : NetworkBehaviour, IPickUpRule
```

Source: [ProductShelf.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/ProductShelf.cs)

A placed shelf of products. Each spot holds one product.

**Properties**

```csharp
public int SpotCount { get; }
```

```csharp
public bool CanPickUp { get; }
```

**Events**

```csharp
public event Action Changed
```

Raised after what the shelf holds changes.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public SpotStock GetStock(int spot)
```

```csharp
public void SetStock(int spot, SpotStock stock)
```

Replaces what a spot holds. Host only.

```csharp
public override void OnStopNetwork()
```

## ShelfPriceTags

```csharp
public class ShelfPriceTags : PriceTagGroup
```

Source: [ShelfPriceTags.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/ShelfPriceTags.cs)

A price tag under each stocked spot of a product shelf.

**Methods**

```csharp
protected override void Start()
```

```csharp
protected override void OnDestroy()
```

```csharp
protected override void Refresh()
```

## SpotStock

```csharp
public struct SpotStock
```

Source: [SpotStock.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/SpotStock.cs)

Items of one product held together, in a crate or a shelf spot. `Product` means nothing while the count is zero.

**Fields**

```csharp
public int Product
```

```csharp
public int Count
```

**Constructors**

```csharp
public SpotStock(int product, int count)
```

**Properties**

```csharp
public bool IsEmpty { get; }
```

**Methods**

```csharp
public static bool TryMove(ref SpotStock from, ref SpotStock to, int toLimit)
```

Moves one item, if there is one and the destination is for the same product and below its limit.

## StockCrate

```csharp
public class StockCrate : NetworkBehaviour, IInteractable
```

Source: [StockCrate.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/StockCrate.cs)

A delivered crate. It either rests where the host put it, or follows the player carrying it.

**Properties**

```csharp
public SpotStock Contents { get; }
```

```csharp
public bool IsEmpty { get; }
```

```csharp
public ProductSO Product { get; }
```

The product held, or null while the crate is empty.

```csharp
public bool IsHeld { get; }
```

```csharp
public bool IsParcel { get; }
```

A delivery parcel: it holds no stock, and is not shelved, binned or saved.

```csharp
public string Destination { get; }
```

Where a parcel is going.

```csharp
public NetworkObject Holder { get; }
```

The player carrying it, or null.

```csharp
public Bicycle LoadedOn { get; }
```

The bicycle a parcel is loaded on, or null.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopServer()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void SetContents(SpotStock contents)
```

Fills or empties the crate. Host only.

```csharp
public void MakeParcel(string destination)
```

Makes this crate a parcel for a door. Host only.

```csharp
public bool LoadOn(Bicycle bicycle)
```

Puts a held parcel on a bicycle's seat, if there is room. Host only.

```csharp
public void PickUp(NetworkObject holder)
```

Gives the crate to a player. Host only.

```csharp
public void PutDown(Vector3 position, float yaw)
```

Takes the crate off whoever holds it and leaves it at a point. Host only.

## StockDelivery

```csharp
public class StockDelivery : NetworkBehaviour
```

Source: [StockDelivery.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/StockDelivery.cs)

Ordered stock on its way. Orders wait here; after a short delay the host sends a truck with them, which parks in the yard behind the shop and does not leave until it has been unloaded.

**Properties**

```csharp
public DeliveryStatus Status { get; }
```

```csharp
public int PendingCount { get; }
```

Orders waiting for a truck, on any machine.

```csharp
public int Capacity { get; }
```

```csharp
public bool CanOrder { get; }
```

Whether another crate fits on the next truck.

**Methods**

```csharp
public static string Describe(DeliveryStatus status, int pending, int capacity)
```

What the computer says about the delivery.

```csharp
public bool TryOrder(int product)
```

Adds a crate of a product to the next truck, unless it is full. Host only.

```csharp
public (List<int> pending, bool parked) Snapshot()
```

The orders still to come, for saving: waiting for a truck, or on one that has not yet parked, and whether the truck is parked, which then holds the rest as crates. Host only.

```csharp
public void Restore(IEnumerable<int> pending, bool parked)
```

Puts back saved orders and, if it was there, the parked truck. Host only.

```csharp
public bool DispatchNow()
```

Sends the waiting orders now. Host only.

```csharp
public void SendAway()
```

Takes the truck away at once, leaving its crates where they are. Host only.

```csharp
public void ReportStatus(DeliveryStatus status)
```

Called by the truck as it changes what it is doing. Host only.

```csharp
public void TruckLeft()
```

Called by the truck as it drives out of the game. Host only.

## TruckRoute

```csharp
public static class TruckRoute
```

Source: [TruckRoute.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/TruckRoute.cs)

The truck's way in and out of the yard, as a list of steps: drive along the road, turn, reverse in; and later pull out, turn and drive off. Pure data, so it can be tested.

**Methods**

```csharp
public static List<Step> Arrive(Vector3 start, Vector3 turn, Vector3 park, Quaternion parkFacing, float driveSpeed, float creepSpeed)
```

From the road, past the turning point and backwards into the parking spot. The truck ends facing the way `parkFacing` says (cab towards the road) with its rear to the shop.

```csharp
public static List<Step> Leave(Vector3 turn, Vector3 park, Quaternion parkFacing, Vector3 exit, float driveSpeed, float creepSpeed)
```

From the parking spot forward to the turning point, round and away down the road.

```csharp
public static bool IsOnBed(Vector3 local, Vector3 size)
```

Whether a point, in the truck's own space, is on the loading bed. The box is centred on the origin.

## TruckRoute.Step

```csharp
public readonly struct Step
```

Source: [TruckRoute.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/TruckRoute.cs)

One leg: move to a point, or (speed 0) turn on the spot, ending facing a way.

**Constructors**

```csharp
public Step(Vector3 to, float speed, bool faceMotion, Quaternion facing)
```

**Properties**

```csharp
public Vector3 To { get; }
```

```csharp
public float Speed { get; }
```

Metres a second; 0 turns on the spot.

```csharp
public bool FaceMotion { get; }
```

Face the way it is moving, rather than the fixed way in `Facing`.

```csharp
public Quaternion Facing { get; }
```

## TruckSO

```csharp
public class TruckSO : ScriptableObject
```

Source: [TruckSO.cs](../../Assets/CatQuarium/Scripts/Shop/Stock/TruckSO.cs)

How the delivery truck behaves: when it comes, how it drives and how much it carries.

**Properties**

```csharp
public float DispatchSeconds { get; }
```

```csharp
public int Capacity { get; }
```

```csharp
public float DriveSpeed { get; }
```

```csharp
public float CreepSpeed { get; }
```

```csharp
public float TurnDegreesPerSecond { get; }
```

```csharp
public float CheckSeconds { get; }
```
