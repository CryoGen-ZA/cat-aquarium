# CatQuarium.Aquatics.Breeding

[API index](README.md)

## BreedingRefusal

```csharp
public enum BreedingRefusal
```

Source: [BreedingRules.cs](../../Assets/CatQuarium/Scripts/Aquatics/Breeding/BreedingRules.cs)

Why a tank's fish will not breed.

**Values**

```csharp
None
```

```csharp
NeedsPair
```

```csharp
DifferentSpecies
```

```csharp
NoRoom
```

## BreedingRoom

```csharp
public class BreedingRoom : MonoBehaviour
```

Source: [BreedingRoom.cs](../../Assets/CatQuarium/Scripts/Aquatics/Breeding/BreedingRoom.cs)

The breeding room's tanks. The host puts one in each spot the business owns, and breeds them as a day ends.

**Properties**

```csharp
public int SpotCount { get; }
```

**Methods**

```csharp
public BreedingTank TankAt(int spot)
```

The tank in a spot, or null if there is none.

```csharp
public void Open(BusinessUpgrades owned)
```

Spawns any tank the business owns that is not there yet. Does nothing except on the host.

## BreedingRoom.Spot

```csharp
public struct Spot
```

Source: [BreedingRoom.cs](../../Assets/CatQuarium/Scripts/Aquatics/Breeding/BreedingRoom.cs)

**Fields**

```csharp
public Transform Place
```

```csharp
public int Level
```

## BreedingRules

```csharp
public static class BreedingRules
```

Source: [BreedingRules.cs](../../Assets/CatQuarium/Scripts/Aquatics/Breeding/BreedingRules.cs)

Which fish breed, and what their young are like.

**Methods**

```csharp
public static BreedingRefusal Check(TankSO tank, IReadOnlyList<FishCatch> contents)
```

Only a tank holding exactly two fish of one species, with room for another, breeds.

```csharp
public static List<FishCatch> Offspring(TankSO tank, IReadOnlyList<FishCatch> contents, BreedingSO config, float caughtMutationChance, Func<float> random)
```

The young the tank's pair have in a night, no more than the tank has room for.

- `tank`: The tank they are in.
- `contents`: Its fish.
- `config`: Breeding tuning.
- `caughtMutationChance`: Chance of a rare colour when neither parent has one.
- `random`: Gives values from 0 to 1.
- Returns: Empty if the tank's fish will not breed.

## BreedingSO

```csharp
public class BreedingSO : ScriptableObject
```

Source: [BreedingSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Breeding/BreedingSO.cs)

Tuning for breeding: how many young a pair has and what they take after.

**Properties**

```csharp
public int MinBrood { get; }
```

```csharp
public int MaxBrood { get; }
```

```csharp
public float QualitySwing { get; }
```

```csharp
public float OneRareParentChance { get; }
```

```csharp
public float TwoRareParentsChance { get; }
```

## BreedingTank

```csharp
public class BreedingTank : MonoBehaviour, ITankNote
```

Source: [BreedingTank.cs](../../Assets/CatQuarium/Scripts/Aquatics/Breeding/BreedingTank.cs)

Lets the pair in a tank have young overnight.

**Properties**

```csharp
public FishTank Tank { get; }
```

```csharp
public string Note { get; }
```

**Methods**

```csharp
public void Breed()
```

Adds the night's young, if the tank's fish breed. Host only.
