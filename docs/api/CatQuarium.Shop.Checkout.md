# CatQuarium.Shop.Checkout

[API index](README.md)

## CounterItem

```csharp
public class CounterItem : MonoBehaviour, IInteractable
```

Source: [CounterItem.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/CounterItem.cs)

One of a customer's goods. On the counter it can be scanned, then bagged.

**Methods**

```csharp
public void Set(Customer customer, int index, string itemName)
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

## CurrencySO

```csharp
public class CurrencySO : ScriptableObject
```

Source: [CurrencySO.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/CurrencySO.cs)

What each note and coin looks like.

**Methods**

```csharp
public GameObject Piece(int face)
```

## Till

```csharp
public class Till : NetworkBehaviour, IInteractable, IPickUpRule
```

Source: [Till.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/Till.cs)

A placed cash register, where customers queue and pay. Customers stand on its forward side and the cashier behind it. The host owns the queue and takes the money. Anyone may serve, one at a time.

**Properties**

```csharp
public Customer Serving { get; }
```

The customer at the counter, or null.

```csharp
public int QueueLength { get; }
```

How many customers are waiting or being served.

```csharp
public bool CanPickUp { get; }
```

```csharp
public bool CanMove { get; }
```

Not while anyone is queuing or serving at it.

```csharp
public bool HasCashier { get; }
```

```csharp
public bool Refused { get; }
```

Whether the last change offered was too little.

```csharp
public TillCounter Counter { get; }
```

```csharp
public TillScreen Screen { get; }
```

```csharp
public Transform ViewPoint { get; }
```

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopClient()
```

```csharp
public void Join(Customer customer)
```

Adds a customer to the back of the queue. Host only.

```csharp
public int PlaceOf(Customer customer)
```

How many are ahead of a customer in the queue, or -1 if it is not in it. Host only.

```csharp
public bool TryGetQueueSpot(int place, BuildArea shop, out Vector3 spot)
```

Where to stand with this many ahead: straight back from the counter, then along it where there is no room.

- Returns: False if there is nowhere to stand at the counter at all.

```csharp
public void Serve(Customer customer)
```

Marks the customer that has reached the counter. Host only.

```csharp
public void Leave(Customer customer)
```

Takes a customer out of the queue, if it is in it.

```csharp
public void CounterSlot(int index, bool scanned, out Vector3 position, out Quaternion rotation)
```

Where an item lies on the counter. Scanned ones are moved across to the cashier's side.

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public bool IsCollected(int index)
```

```csharp
public void SetClickable(bool clickable)
```

Turns the drawer compartments and Done button on for the local cashier.

```csharp
public void Pay(TillSale sale)
```

Hands over the change laid out.

**Network calls**

```csharp
[ServerRpc]
public void RequestCollect(int index, NetworkConnection sender = null)
```

```csharp
[ServerRpc]
public void ClearRefusal(NetworkConnection sender = null)
```

```csharp
[ServerRpc]
private void RequestUse(NetworkObject player, NetworkConnection sender = null)
```

```csharp
[ServerRpc]
private void RequestRelease(NetworkConnection sender = null)
```

```csharp
[ServerRpc]
private void RequestPay(Customer customer, int change, NetworkConnection sender = null)
```

## TillCounter

```csharp
public class TillCounter : MonoBehaviour
```

Source: [TillCounter.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/TillCounter.cs)

What can be seen at a till on every machine: the customer's money on the counter, the drawer, change laid out and the screen.

**Properties**

```csharp
public TillSale Sale { get; }
```

The payment being made, or null.

**Methods**

```csharp
public void AddChange(int face)
```

Lays out one piece of change from the drawer. For the cashier.

```csharp
public void TakeBack(int index)
```

```csharp
public void TakeBackAll()
```

## TillPanel

```csharp
public class TillPanel : InteractionPanel
```

Source: [TillPanel.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/TillPanel.cs)

The local player at a till: the camera moves over the counter, and the cursor picks up money and gives change. A gamepad moves the cursor with the left stick and clicks with the south button. E or Escape leaves.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public bool TryUse(Till till)
```

Starts serving at a till, unless another screen is open.

```csharp
public void Leave()
```

Steps away from the till.

```csharp
protected override void OnClosed()
```

## TillSale

```csharp
public class TillSale
```

Source: [TillSale.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/TillSale.cs)

One payment at a till: which of the customer's notes and coins are in the drawer, and the change laid out.

**Constructors**

```csharp
public TillSale(int total, int cash)
```

**Properties**

```csharp
public int Total { get; }
```

```csharp
public int Cash { get; }
```

```csharp
public int ChangeDue { get; }
```

```csharp
public IReadOnlyList<int> Tendered { get; }
```

What the customer holds out, piece by piece, largest first.

```csharp
public IReadOnlyList<int> Change { get; }
```

The pieces laid out to give back.

```csharp
public int Collected { get; }
```

```csharp
public bool AllCollected { get; }
```

```csharp
public int Received { get; }
```

```csharp
public int ChangeOut { get; }
```

```csharp
public bool IsEnough { get; }
```

**Methods**

```csharp
public bool IsCollected(int index)
```

```csharp
public bool Collect(int index)
```

Moves one of the customer's pieces into the drawer.

- Returns: False if there is no such piece, or it is already in.

```csharp
public bool AddChange(int face)
```

Lays out a piece of change. Only once all the customer's money is in.

```csharp
public void TakeBack(int index)
```

```csharp
public void TakeBackAll()
```

## TillScreen

```csharp
public class TillScreen : MonoBehaviour
```

Source: [TillScreen.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/TillScreen.cs)

The register's screen: what is being rung up, what has been paid and what change is due.

**Properties**

```csharp
public bool Hovered { set; }
```

Lights up the Done button while the cashier points at it.

**Methods**

```csharp
public void Show(Customer customer, TillSale sale, bool refused)
```

Matches the screen to the till. Cheap to call every frame.

## TillTarget

```csharp
public class TillTarget : MonoBehaviour
```

Source: [TillTarget.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/TillTarget.cs)

Something the cashier can click at a till. Needs a collider.

**Properties**

```csharp
public TillTargetKind Kind { get; }
```

```csharp
public int Value { get; }
```

**Methods**

```csharp
public void Set(TillTargetKind targetKind, int targetValue, Transform shown)
```

```csharp
public void Hover(bool on)
```

## TillTargetKind

```csharp
public enum TillTargetKind
```

Source: [TillTargetKind.cs](../../Assets/CatQuarium/Scripts/Shop/Checkout/TillTargetKind.cs)

**Values**

```csharp
Cash
```

One of the customer's pieces on the counter.

```csharp
Slot
```

A compartment of the drawer.

```csharp
Change
```

A piece of change laid out.

```csharp
Done
```
