# CatQuarium.Shop.Reputation

[API index](README.md)

## ReputationHud

```csharp
public class ReputationHud : MonoBehaviour
```

Source: [ReputationHud.cs](../../Assets/CatQuarium/Scripts/Shop/Reputation/ReputationHud.cs)

The shop's reputation as stars, under its money in the corner of the screen.

## ReputationRules

```csharp
public static class ReputationRules
```

Source: [ReputationRules.cs](../../Assets/CatQuarium/Scripts/Shop/Reputation/ReputationRules.cs)

The sums behind reputation and decoration, apart from the shop they are about.

**Methods**

```csharp
public static float Rate(ReputationSO config, bool paid, int got, int wanted, bool lostPatience, bool shortChanged)
```

What a customer thought of the service, from 0 to 100.

- `config`: The ratings.
- `paid`: Whether they bought something.
- `got`: How many of the things wanted they got.
- `wanted`: How many things they wanted.
- `lostPatience`: Whether they were kept waiting too long.
- `shortChanged`: Whether they were handed too little change.

```csharp
public static float Upkeep(ReputationSO config, DirtLevel floor, float dirtyTankShare)
```

What is left of a rating given the state the store is in, from 0 to 1.

- `config`: How much dirt matters.
- `floor`: How dirty the floor is.
- `dirtyTankShare`: The share of tanks of fish for sale that are dirty.

```csharp
public static float After(float reputation, float rating, float pull)
```

A reputation after one more visit.

```csharp
public static float At(Vector3 values, float reputation)
```

A multiplier at a reputation, given its values at 0, 50 and 100.

```csharp
public static int ScaleWants(int count, float multiplier, double roll, int most)
```

A number of wants scaled by a multiplier. A fraction left over is the chance of one more, so that small bonuses still tell over many customers.

- `count`: The wants before scaling.
- `multiplier`: How much to scale by.
- `roll`: A random number from 0 up to 1.
- `most`: The most allowed.

```csharp
public static float Repeated(float each, int count, float repeatWorth)
```

The percentage some copies of one decoration add, each worth less than the one before.

```csharp
public static float DisplayTank(ReputationSO config, int plants, int hardscape, bool painted, int fish, bool dirty)
```

The percentage one display tank adds: some for being there, and more the better it is done up, as long as it is kept clean.

```csharp
public static float DisplayTanks(List<float> each, float furtherWorth)
```

The percentage several display tanks add together: the best in full, the others in part. Sorts the list.

## ReputationSO

```csharp
public class ReputationSO : ScriptableObject
```

Source: [ReputationSO.cs](../../Assets/CatQuarium/Scripts/Shop/Reputation/ReputationSO.cs)

How the shop earns its reputation, what decorations add, and what both do to customers. Ratings and reputation run from 0 to 100; bonuses are percentages.

**Properties**

```csharp
public float Start { get; }
```

```csharp
public float Pull { get; }
```

```csharp
public float ServedInFull { get; }
```

```csharp
public float ServedBarely { get; }
```

```csharp
public float LeftEmptyHanded { get; }
```

```csharp
public float RanOutOfPatience { get; }
```

```csharp
public float ShortChangePenalty { get; }
```

```csharp
public float DirtyFloor { get; }
```

```csharp
public float FilthyFloor { get; }
```

```csharp
public float DirtyTanks { get; }
```

```csharp
public Vector3 Visitors { get; }
```

```csharp
public Vector3 Wants { get; }
```

```csharp
public Vector3 Prices { get; }
```

```csharp
public int MostWants { get; }
```

```csharp
public float RepeatWorth { get; }
```

```csharp
public float MostFromDecorations { get; }
```

```csharp
public float DisplayTank { get; }
```

```csharp
public float DisplayTankDoneUp { get; }
```

```csharp
public int PlantsWanted { get; }
```

```csharp
public int HardscapeWanted { get; }
```

```csharp
public int FishWanted { get; }
```

```csharp
public float FurtherTankWorth { get; }
```

## ReputationSummary

```csharp
public class ReputationSummary
```

Source: [ReputationSummary.cs](../../Assets/CatQuarium/Scripts/Shop/Reputation/ReputationSummary.cs)

The reputation and decoration bonus spelled out, with what they do to customers.

**Constructors**

```csharp
public ReputationSummary(VisualElement root)
```

**Methods**

```csharp
public void Show(ShopReputation shop)
```

## ShopReputation

```csharp
public class ShopReputation : NetworkBehaviour
```

Source: [ShopReputation.cs](../../Assets/CatQuarium/Scripts/Shop/Reputation/ShopReputation.cs)

What the town thinks of the shop, and how well it is decorated. The host owns the reputation; each machine works out the decoration from what it can see standing in the shop.

**Properties**

```csharp
public ReputationSO Config { get; }
```

```csharp
public float Value { get; }
```

From 0 to 100. Meaningful once spawned.

```csharp
public float Stars { get; }
```

The reputation as shown, from 0 to 5.

```csharp
public float FromDecorations { get; }
```

The percentage added by plants, posters and the like.

```csharp
public float FromDisplayTanks { get; }
```

The percentage added by display tanks.

```csharp
public float Decoration { get; }
```

The whole decoration bonus, as a percentage.

```csharp
public float Visitors { get; }
```

How often customers come, compared with usual.

```csharp
public float Wants { get; }
```

How many things customers want, compared with usual.

```csharp
public float Prices { get; }
```

How high a price customers accept, compared with usual.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public void Record(float rating)
```

Takes in what one customer thought of their visit, marked down for the state of the store. Host only.

```csharp
public void Restore(float value)
```

Sets the reputation, as when loading a save. Host only.

```csharp
public void RecountNow()
```

Counts the decorations again now, rather than waiting.

## StarRating

```csharp
public class StarRating : VisualElement
```

Source: [StarRating.cs](../../Assets/CatQuarium/Scripts/Shop/Reputation/StarRating.cs)

Five stars in a row, filled from the left to show a score out of five.

**Constructors**

```csharp
public StarRating(float size)
```

- `size`: The width and height of one star, in pixels.

**Methods**

```csharp
public void Show(float score)
```

Shows a score from 0 to 5.
