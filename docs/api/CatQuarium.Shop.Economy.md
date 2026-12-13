# CatQuarium.Shop.Economy

[API index](README.md)

## BusinessAccount

```csharp
public class BusinessAccount : NetworkBehaviour
```

Source: [BusinessAccount.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/BusinessAccount.cs)

The money the shop has, shared by everyone. The host owns it. Below nothing, the shop is in debt.

**Properties**

```csharp
public EconomySO Config { get; }
```

```csharp
public int Balance { get; }
```

Cents held. Meaningful once spawned.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public void Add(int amount)
```

Adds cents, or takes them with a negative amount. Host only.

```csharp
public bool TrySpend(int cost)
```

Takes cents for a purchase, or nothing if there is not enough. Host only.

```csharp
public static bool CanAfford(int balance, int cost)
```

Whether a balance covers a cost.

```csharp
public void Restore(int balance)
```

Sets the balance to a saved one. Host only.

```csharp
public static int After(int balance, int change)
```

A balance after a change, which may leave a debt. Never wraps round at either end.

## EconomySO

```csharp
public class EconomySO : ScriptableObject
```

Source: [EconomySO.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/EconomySO.cs)

The business's money: Fins.

**Properties**

```csharp
public int StartingBalance { get; }
```

In cents.

```csharp
public int MaxPrice { get; }
```

In cents.

```csharp
public Sprite FinIcon { get; }
```

```csharp
public int BilledHoursPerDay { get; }
```

```csharp
public RunningCosts BaseRunningCosts { get; }
```

What the shop costs before anything is added to it.

## FinsHud

```csharp
public class FinsHud : MonoBehaviour
```

Source: [FinsHud.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/FinsHud.cs)

The business's balance, in the corner of the screen.

## ISellable

```csharp
public interface ISellable
```

Source: [ISellable.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/ISellable.cs)

Something the players can put a price on. One price covers every item of its kind.

**Properties**

```csharp
string PriceKey { get; }
```

Identifies the kind, over the network and in saves.

```csharp
string DisplayName { get; }
```

```csharp
int DefaultPrice { get; }
```

The price until the players set one, in cents.

## Money

```csharp
public static class Money
```

Source: [Money.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/Money.cs)

Sums of money. Every amount is a whole number of cents, so totals and change come out exact.

**Fields**

```csharp
public const int PerFin = 100
```

```csharp
public const int Smallest = 5
```

The smallest coin, so every price and sum is a multiple of it.

**Properties**

```csharp
public static IReadOnlyList<int> Denominations { get; }
```

The notes and coins, in cents, largest first.

**Methods**

```csharp
public static int IndexOf(int face)
```

Where a note or coin comes in `Denominations`, or -1 if there is no such one.

```csharp
public static int FromFins(int fins)
```

Cents in a whole number of Fins, as written in the config assets.

```csharp
public static int Round(double cents)
```

The nearest sum that can be paid in coins.

```csharp
public static string Format(int cents)
```

An amount with its currency, such as "12.35 Fins".

```csharp
public static string Number(int cents)
```

An amount alone, such as "12.35".

```csharp
public static string Face(int cents)
```

What is written on a note or coin, such as "500" or "0.50".

```csharp
public static void Split(int cents, List<int> into)
```

Fills `into` with the fewest notes and coins that make an amount, largest first.

## PriceList

```csharp
public class PriceList : NetworkBehaviour
```

Source: [PriceList.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/PriceList.cs)

The shop's prices, shared by everyone. The host owns them.

**Properties**

```csharp
public IEnumerable<KeyValuePair<string, int>> Chosen { get; }
```

The prices the players have set, by `ISellable.PriceKey`.

**Events**

```csharp
public event Action Changed
```

Raised after a price changes.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public int Get(ISellable item)
```

What one of these sells for, in cents. Meaningful once spawned.

```csharp
public void Restore(string key, int price)
```

Sets a saved price. Host only.

```csharp
public static int Stepped(int price, int step, int max)
```

A price after a step, kept between nothing and the most allowed.

**Network calls**

```csharp
[ServerRpc]
public void RequestStep(string key, int defaultPrice, int step)
```

Asks the host to raise a price, or lower it with a negative step.

## PricePanel

```csharp
public class PricePanel : InteractionPanel
```

Source: [PricePanel.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/PricePanel.cs)

Screen for setting the price of one kind of item.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public void Open(ISellable item)
```

Shows an item's price, unless another screen is open.

```csharp
protected override void OnClosed()
```

## PriceTagGroup

```csharp
public abstract class PriceTagGroup : MonoBehaviour
```

Source: [PriceTagGroup.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/PriceTagGroup.cs)

The price tags of one thing in the shop, kept up to date with the price list.

**Properties**

```csharp
protected int LineCount { get; }
```

**Methods**

```csharp
protected virtual void Start()
```

```csharp
protected virtual void OnDestroy()
```

```csharp
public static string Format(string name, int price)
```

How a name and its price read on a tag.

```csharp
protected abstract void Refresh()
```

Rewrites every line.

```csharp
protected int PriceOf(ISellable item)
```

What one of these sells for.

```csharp
protected void SetLine(int line, string text)
```

Writes a line on both sides, or hides it when there is no text.

## RunningCosts

```csharp
public struct RunningCosts
```

Source: [RunningCosts.cs](../../Assets/CatQuarium/Scripts/Shop/Economy/RunningCosts.cs)

What something adds to the shop's bills while the shop has it.

**Constructors**

```csharp
public RunningCosts(int rentPerDay, float electricityPerHour, float waterPerHour)
```

**Properties**

```csharp
public int Rent { get; }
```

Cents of rent each day.

```csharp
public int Electricity { get; }
```

Cents of electricity each hour.

```csharp
public int Water { get; }
```

Cents of water each hour.

```csharp
public int PerHour { get; }
```

Cents of electricity and water each hour.

```csharp
public bool IsFree { get; }
```

```csharp
public bool IsNegative { get; }
```

**Methods**

```csharp
public int PerDay(int hours)
```

Cents over a whole day of `hours` billed hours.

```csharp
public string Describe(int hours)
```

Such as "+0.40/h, 4.80 Fins/day", or an empty string for something free to run.
