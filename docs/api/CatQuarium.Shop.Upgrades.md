# CatQuarium.Shop.Upgrades

[API index](README.md)

## BusinessUpgrades

```csharp
public partial class BusinessUpgrades : UpgradeHolder
```

Source: [BusinessUpgrades.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/BusinessUpgrades.cs)

The upgrades the shop owns, shared by everyone. A scene object beside the business's money.

**Properties**

```csharp
public static BusinessUpgrades Instance { get; }
```

The scene's one, or null.

```csharp
public override UpgradeScope Scope { get; }
```

**Events**

```csharp
public static event Action<BusinessUpgrades> AnyChanged
```

Raised with the shop's upgrades when its levels change, and with null as it leaves the game. For things that outlast a session.

**Methods**

```csharp
protected override void Awake()
```

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopNetwork()
```

**Network calls**

```csharp
[ServerRpc]
public void RequestBuy(UpgradeKind kind, int tier)
```

Asks the host to buy a tier. Any player may.

## PlayerUpgrades

```csharp
public class PlayerUpgrades : UpgradeHolder
```

Source: [PlayerUpgrades.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/PlayerUpgrades.cs)

One player's own upgrades. The host keeps them with that player's fish.

**Properties**

```csharp
public override UpgradeScope Scope { get; }
```

**Methods**

```csharp
protected override void Awake()
```

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public void Refresh()
```

Sends the levels again after the host has restored saved ones. Host only.

**Network calls**

```csharp
[ServerRpc]
public void RequestBuy(UpgradeKind kind, int tier)
```

Asks the host to buy a tier for this player.

## UpgradeCatalogSO

```csharp
public class UpgradeCatalogSO : ScriptableObject
```

Source: [UpgradeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeCatalogSO.cs)

Every upgrade that can be bought. A level is how many tiers of a track are owned.

**Properties**

```csharp
public IReadOnlyList<UpgradeTrack> Tracks { get; }
```

```csharp
public static int KindCount { get; }
```

How many kinds of upgrade there are, for arrays of levels.

**Methods**

```csharp
public UpgradeTrack Find(UpgradeKind kind)
```

The track of a kind, or null.

```csharp
public float Value(UpgradeKind kind, int level, float without)
```

The value of the tier at a level, or `without` at level zero.

```csharp
public static string Refusal(int level, int tier, int price, int balance)
```

Why a tier cannot be bought, or null if it can.

- `level`: Tiers of the track already owned.
- `tier`: The tier wanted, counting from 1.
- `price`: Its cost in cents.
- `balance`: Cents held.

## UpgradeGate

```csharp
public class UpgradeGate : MonoBehaviour
```

Source: [UpgradeGate.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeGate.cs)

Shapes the shop to what the business owns: takes walls down, lights new rooms and opens floor to build on.

**Methods**

```csharp
public void GetBarriers(List<GameObject> into)
```

Adds what stands in the way until bought, so that paths can be worked out as if it all were.

## UpgradeGate.Part

```csharp
public struct Part
```

Source: [UpgradeGate.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeGate.cs)

**Fields**

```csharp
public GameObject Target
```

```csharp
public string ModelPart
```

```csharp
public UpgradeKind Kind
```

```csharp
public int Level
```

```csharp
public bool WhenOwned
```

## UpgradeHolder

```csharp
public abstract class UpgradeHolder : NetworkBehaviour
```

Source: [UpgradeHolder.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeHolder.cs)

The upgrade levels of one owner, a player or the business. The host decides them.

**Properties**

```csharp
public UpgradeCatalogSO Catalog { get; }
```

```csharp
public abstract UpgradeScope Scope { get; }
```

**Events**

```csharp
public event Action Changed
```

Raised on every machine after a level changes.

**Methods**

```csharp
protected virtual void Awake()
```

```csharp
public int Level(UpgradeKind kind)
```

```csharp
public float Value(UpgradeKind kind, float without)
```

The value of the owned tier, or `without` if none is.

```csharp
public void SetLevel(UpgradeKind kind, int level)
```

Sets a level without charging for it, limited to what the track has. Host only.

```csharp
protected void Bind(int[] levels)
```

Uses an array as the host's record of the levels, so that it can outlive this object.

```csharp
protected void Publish()
```

Sends the host's record to everyone. Host only.

```csharp
protected void Buy(UpgradeKind kind, int tier)
```

Pays for the next tier of a track. A stale request for a tier already owned does nothing. Host only.

## UpgradeKind

```csharp
public enum UpgradeKind
```

Source: [UpgradeKind.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeKind.cs)

What an upgrade track improves. Saves refer to these by number, so only ever add to the end.

**Values**

```csharp
StoreExpansion
```

```csharp
BreedingRoom
```

```csharp
FishingRod
```

```csharp
MovementSpeed
```

```csharp
BikeSpeed
```

```csharp
Bucket
```

```csharp
StockRange
```

## UpgradeScope

```csharp
public enum UpgradeScope
```

Source: [UpgradeKind.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeKind.cs)

Who an upgrade belongs to.

**Values**

```csharp
Business
```

Bought once and shared by every player.

```csharp
Personal
```

Bought by, and for, one player.

## UpgradeTier

```csharp
public class UpgradeTier
```

Source: [UpgradeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeCatalogSO.cs)

One purchase on a track.

**Constructors**

```csharp
public UpgradeTier(string name, string description, int price, float value = 0f, RunningCosts runningCosts = default)
```

**Properties**

```csharp
public string Name { get; }
```

```csharp
public string Description { get; }
```

```csharp
public int Price { get; }
```

Cents it costs.

```csharp
public float Value { get; }
```

```csharp
public RunningCosts RunningCosts { get; }
```

## UpgradeTrack

```csharp
public class UpgradeTrack
```

Source: [UpgradeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Shop/Upgrades/UpgradeCatalogSO.cs)

Upgrades of one kind, bought in order.

**Constructors**

```csharp
public UpgradeTrack(UpgradeKind kind, UpgradeScope scope, string title, params UpgradeTier[] tiers)
```

**Properties**

```csharp
public UpgradeKind Kind { get; }
```

```csharp
public UpgradeScope Scope { get; }
```

```csharp
public string Title { get; }
```

```csharp
public IReadOnlyList<UpgradeTier> Tiers { get; }
```
