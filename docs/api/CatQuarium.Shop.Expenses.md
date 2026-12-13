# CatQuarium.Shop.Expenses

[API index](README.md)

## Charges

```csharp
public struct Charges
```

Source: [Charges.cs](../../Assets/CatQuarium/Scripts/Shop/Expenses/Charges.cs)

The running costs of several things added together, in cents.

**Properties**

```csharp
public int Rent { get; }
```

Each day.

```csharp
public int Electricity { get; }
```

Each hour.

```csharp
public int Water { get; }
```

Each hour.

```csharp
public int PerHour { get; }
```

Electricity and water each hour.

**Methods**

```csharp
public int PerDay(int hours)
```

Cents over a whole day of `hours` billed hours.

```csharp
public void Add(RunningCosts costs)
```

```csharp
public void Add(UpgradeTrack track, int level)
```

Adds every tier owned of a track.

## ShopBills

```csharp
public class ShopBills : NetworkBehaviour
```

Source: [ShopBills.cs](../../Assets/CatQuarium/Scripts/Shop/Expenses/ShopBills.cs)

Meters the shop's electricity and water through the day, and takes them with the rent when it ends. A scene object beside the business's money.

**Properties**

```csharp
public int UsedElectricity { get; }
```

Cents of electricity used so far today.

```csharp
public int UsedWater { get; }
```

Cents of water used so far today.

```csharp
public int HoursPerDay { get; }
```

How many hours a day is billed as.

```csharp
public (float electricity, float water) Metered { get; }
```

Today's usage at full precision, for saving. Host only.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public Charges Current()
```

What the shop costs to run as it stands.

```csharp
public int ExpectedBill()
```

What will be due when the day ends, if nothing changes before then.

```csharp
public void Restore(float electricity, float water)
```

Sets today's usage to a saved one. Call after the clock has been restored. Host only.

## Usage

```csharp
public struct Usage
```

Source: [Usage.cs](../../Assets/CatQuarium/Scripts/Shop/Expenses/Usage.cs)

Electricity and water used so far in a day, in cents. Fractions are kept until the bill is paid.

**Constructors**

```csharp
public Usage(double electricity, double water)
```

**Properties**

```csharp
public double Electricity { get; }
```

```csharp
public double Water { get; }
```

**Methods**

```csharp
public void Add(Charges rate, double hours)
```

Adds what running at a rate for some hours uses.

```csharp
public int Bill(int rent)
```

The cents due for this usage and a day's rent.
