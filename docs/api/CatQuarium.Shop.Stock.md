# CatQuarium.Shop.Stock

[API index](README.md)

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

- `hasSpot`: Whether a delivery spot is free.
- `price`: Cents the crate costs.
- `balance`: Cents held.

**Network calls**

```csharp
[ServerRpc]
public void RequestOrder(int product)
```

Asks the host to deliver a crate of a product, paid for by the business.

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
public ProductSO Product { get; }
```

```csharp
public bool IsHeld { get; }
```

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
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
public void PickUp(NetworkObject holder)
```

Gives the crate to a player. Host only.

```csharp
public void PutDown(Vector3 position, float yaw)
```

Takes the crate off whoever holds it and leaves it at a point. Host only.
