# CatQuarium.Shop.Customers

[API index](README.md)

## Customer

```csharp
public class Customer : NetworkBehaviour, IInteractable
```

Source: [Customer.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Customer.cs)

One cat out shopping. Its behaviour graph decides what comes next, and calls the steps here to do it; the graph runs on the host only. Other machines see what it wants, holds and says.

**Properties**

```csharp
public int WantCount { get; }
```

```csharp
public int GoodsCount { get; }
```

```csharp
public int CurrentWant { get; }
```

The want being seen to, or -1.

```csharp
public CustomerStep Step { get; }
```

```csharp
public Remark Remark { get; }
```

```csharp
public float Patience { get; }
```

From 1 (content) down to 0 (leaving). Only meaningful while waiting on someone.

```csharp
public Till Till { get; }
```

The register it has gone to pay at, or null.

```csharp
public bool IsGrumbling { get; }
```

Whether it found the floor dirty, which makes it less patient.

```csharp
public bool IsSettled { get; }
```

While paying: whether the sale is complete and it is only still here until it walks off.

```csharp
public int Cash { get; }
```

Cents held out in payment, or 0.

```csharp
public bool IsWaiting { get; }
```

```csharp
public int Total { get; }
```

Cents rung up so far.

**Events**

```csharp
public event Action Changed
```

Raised after anything other players can see changes.

**Methods**

```csharp
public override void OnStartNetwork()
```

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public Want GetWant(int index)
```

```csharp
public Goods GetGoods(int index)
```

```csharp
public string NameOf(bool isFish, int item)
```

```csharp
public bool TryGetFishWanted(out FishSO species)
```

The fish being waited for, if it is waiting for one.

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void Complain()
```

Told it has not been given enough change. Host only.

```csharp
public void Settle()
```

Told the sale is complete. Host only.

```csharp
public Progress BeginEnter()
```

```csharp
public Progress TickEnter()
```

```csharp
public Progress ChooseWants()
```

```csharp
public Progress NextWant()
```

Moves on to the next thing wanted. Fails when there is none, or the shop has closed.

```csharp
public Progress WantsKind(bool fish)
```

```csharp
public Progress BeginGoToWant()
```

```csharp
public Progress TickGoToWant()
```

```csharp
public Progress BeginTake()
```

```csharp
public Progress TickTake()
```

```csharp
public Progress BeginWaitForFish()
```

```csharp
public Progress TickWaitForFish()
```

```csharp
public Progress SkipWant()
```

```csharp
public Progress HasGoods()
```

```csharp
public Progress BeginQueue()
```

Joins the shortest queue. Fails if there is no register to be reached.

```csharp
public Progress TickQueue()
```

```csharp
public Progress BeginUnload()
```

```csharp
public Progress TickUnload()
```

```csharp
public Progress BeginScanning()
```

```csharp
public Progress TickScanning()
```

```csharp
public Progress BeginPay()
```

```csharp
public Progress TickPay()
```

```csharp
public Progress GiveUp()
```

Leaves without buying: out of the queue, and everything unpaid back where it can go.

```csharp
public Progress BeginLeave()
```

```csharp
public Progress TickLeave()
```

**Network calls**

```csharp
[ServerRpc]
public void RequestHandOver(int order, bool fromTank, int index, FishRecord expected, float fill, bool firstScoop, NetworkConnection sender = null)
```

Completes a bag from the assigned tank or the serving player's bucket. Only the first bag counts.

```csharp
[TargetRpc]
private void ConfirmBag(NetworkConnection connection, int order, int tip)
```

```csharp
[ServerRpc]
public void RequestRingUp(int index, GoodsStage from, NetworkConnection sender = null)
```

Asks the host to scan an item on the counter, or bag one already scanned.

## CustomerDisplay

```csharp
public class CustomerDisplay : MonoBehaviour
```

Source: [CustomerDisplay.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/CustomerDisplay.cs)

What can be seen of a customer on every machine: the bubble over its head, and its goods in its paws or on the counter.

## CustomerSO

```csharp
public class CustomerSO : ScriptableObject
```

Source: [CustomerSO.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/CustomerSO.cs)

Who comes shopping, how often, and how much they will put up with. Times are in seconds.

**Properties**

```csharp
public int MaxAtOnce { get; }
```

```csharp
public Vector2 ArrivalSeconds { get; }
```

```csharp
public float WalkSpeed { get; }
```

```csharp
public int FewestWants { get; }
```

```csharp
public int MostWants { get; }
```

```csharp
public float BrowseSeconds { get; }
```

```csharp
public float RefusalPriceFactor { get; }
```

```csharp
public float FishPatience { get; }
```

```csharp
public float QueuePatience { get; }
```

```csharp
public float TillPatience { get; }
```

```csharp
public float ShortChangeSeconds { get; }
```

```csharp
public float ExactCashChance { get; }
```

## CustomerSpawner

```csharp
public class CustomerSpawner : NetworkBehaviour
```

Source: [CustomerSpawner.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/CustomerSpawner.cs)

Sends customers up the street while the shop is open, with a register and something to sell. Host only.

**Properties**

```csharp
public bool IsOpen { get; }
```

Whether the shop is open for customers.

**Methods**

```csharp
public Vector3 RandomPoint()
```

One of the places customers come from and go to.

```csharp
public Customer Spawn()
```

Sends a customer now. Host only.

## CustomerStep

```csharp
public enum CustomerStep : byte
```

Source: [CustomerEnums.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/CustomerEnums.cs)

What a customer is doing, as far as other players need to know.

**Values**

```csharp
Walking
```

```csharp
WaitingForFish
```

```csharp
Queuing
```

```csharp
Unloading
```

```csharp
Scanning
```

```csharp
Paying
```

```csharp
Leaving
```

## FishPreference

```csharp
public enum FishPreference : byte
```

Source: [ShoppingRules.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/ShoppingRules.cs)

What matters to a customer asking for advice.

**Values**

```csharp
None
```

```csharp
Small
```

```csharp
Large
```

```csharp
Uncommon
```

```csharp
Common
```

```csharp
Marine
```

```csharp
Freshwater
```

## Goods

```csharp
public struct Goods
```

Source: [Goods.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Goods.cs)

Something a customer has taken but not yet paid for.

**Fields**

```csharp
public bool IsFish
```

```csharp
public int Item
```

```csharp
public int Price
```

In cents, as it was when taken.

```csharp
public GoodsStage Stage
```

```csharp
public FishRecord Fish
```

Which fish it is. Meaningless for a product.

## GoodsStage

```csharp
public enum GoodsStage : byte
```

Source: [Goods.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Goods.cs)

Where an item a customer has chosen is on its way through the till.

**Values**

```csharp
Carried
```

```csharp
OnCounter
```

```csharp
Scanned
```

```csharp
Bagged
```

## HandOverPanel

```csharp
public class HandOverPanel : InteractionPanel
```

Source: [HandOverPanel.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/HandOverPanel.cs)

Serves a waiting customer at the glass. Keeps the fish in stock until the bag is sealed.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public void Open(Customer customer)
```

Goes straight to the net unless there is also a choice of fish in the bucket.

```csharp
protected override void OnClosed()
```

## Progress

```csharp
public enum Progress
```

Source: [CustomerEnums.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/CustomerEnums.cs)

How a step of a visit is going.

**Values**

```csharp
Running
```

```csharp
Done
```

```csharp
Failed
```

## Remark

```csharp
public enum Remark : byte
```

Source: [CustomerEnums.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/CustomerEnums.cs)

Something a customer has to say.

**Values**

```csharp
None
```

```csharp
TooPricey
```

```csharp
SoldOut
```

```csharp
NothingForMe
```

```csharp
NotEnoughChange
```

```csharp
WaitedTooLong
```

```csharp
Thanks
```

```csharp
Reserved
```

## ShopWares

```csharp
public static class ShopWares
```

Source: [ShopWares.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/ShopWares.cs)

What stands on the shop floor, as a customer finds it. Host only.

**Methods**

```csharp
public static bool AnyForSale()
```

Whether any shelf or tank holds something to sell.

```csharp
public static bool TryFindApproach(Transform target, BuildArea shop, NavMeshAgent agent, NavMeshPath path, out Vector3 point)
```

A spot on the shop floor beside something, with a whole path to it.

```csharp
public static bool TryFindApproach(Transform target, BuildArea shop, BuildArea bounds, int areas, float extra, NavMeshAgent agent, NavMeshPath path, out Vector3 point)
```

A spot beside something, on certain NavMesh areas, with a whole path to it.

- `shop`: Whose floor height to stand at.
- `bounds`: The spot must be inside this, or anywhere if null.
- `extra`: How much further than usual to stand.

```csharp
public static void List(BuildArea shop, NavMeshAgent agent, NavMeshPath path, FishingSO fishing, List<Want> wares)
```

Fills `wares` with one entry for each item on hand that can be walked to.

```csharp
public static bool Return(int product, ProductCatalogSO products)
```

Puts one unsold product back: beside its own kind if there is room, otherwise in an empty spot.

- Returns: False if every shelf is full.

```csharp
public static bool Return(FishCatch fishCatch)
```

Puts an unsold fish back into a tank that will take it, or failing that a player's bucket.

- Returns: False if nowhere has room.

## ShoppingRules

```csharp
public static class ShoppingRules
```

Source: [ShoppingRules.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/ShoppingRules.cs)

A customer's decisions, apart from the walking about.

**Methods**

```csharp
public static FishPreference PreferenceFor(FishSO species, int trait)
```

Uses a reserved species so the shop always has at least one answer when the request is made.

```csharp
public static bool Accepts(FishPreference preference, FishSO reserved, FishSO suggested)
```

A named request expects an exact match. Advice can be satisfied by another suitable species.

```csharp
public static int Tip(CustomerSO config, bool advice, bool firstScoop, float fill)
```

One tip each for advice, a clean first scoop and releasing inside the fill band.

```csharp
public static float BuyChance(int price, int defaultPrice, float refusalFactor)
```

The chance of buying at a price: certain up to the default, falling evenly to none at `refusalFactor` times the default.

```csharp
public static void RemoveClaimed(List<Want> wares, IReadOnlyList<Want> claimed)
```

Takes off the list the items other customers are still after: one for each of their wants not yet finished with. A thing in the shop can only be promised to one customer.

```csharp
public static void ChooseWants(List<Want> wares, int count, Random random, List<Want> wants)
```

Picks wants from what the shop holds, one entry of `wares` per item on hand, so nothing is wanted more often than it is there. The picked entries are removed.

```csharp
public static int Tender(int total, float exactChance, Random random)
```

The cash a customer holds out for a total: now and then the exact sum, otherwise rounded up to what someone might plausibly have in notes.

## Want

```csharp
public struct Want
```

Source: [Want.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Want.cs)

One thing a customer wants. `Item` is a position in the fish list for a fish, and in the product catalog otherwise.

**Fields**

```csharp
public bool IsFish
```

```csharp
public int Item
```

```csharp
public WantState State
```

```csharp
public FishPreference Preference
```

A preference in place of a named fish. Item still reserves a matching species.

**Constructors**

```csharp
public Want(bool isFish, int item)
```

## WantState

```csharp
public enum WantState : byte
```

Source: [Want.cs](../../Assets/CatQuarium/Scripts/Shop/Customers/Want.cs)

Where a customer has got to with one thing it wants.

**Values**

```csharp
Pending
```

```csharp
Got
```

```csharp
GivenUp
```
