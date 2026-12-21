# CatQuarium.Core.Save

[API index](README.md)

## GameSave

```csharp
public class GameSave : MonoBehaviour
```

Source: [GameSave.cs](../../Assets/CatQuarium/Scripts/Core/Save/GameSave.cs)

The host's saving and loading. Lives on the NetworkManager. Nothing happens unless a slot is chosen before hosting; the game then saves when a day ends and when the game closes. Whatever stops the server must call `Save` first.

**Properties**

```csharp
public SaveStore Store { get; }
```

**Methods**

```csharp
public bool TryChoose(int slot, bool newGame)
```

Picks the slot the next hosted game uses. Call before starting the server.

- `slot`: Numbered from 1.
- `newGame`: Start afresh, replacing whatever the slot holds at the first save.
- Returns: False if there is no readable save to continue.

```csharp
public void Cancel()
```

Forgets the chosen slot without saving.

```csharp
public void Save()
```

Writes the game to the chosen slot, if one is loaded.

## SaveData

```csharp
public class SaveData
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

Everything one save holds.

**Fields**

```csharp
public const int CurrentVersion = 3
```

Raise when a change would stop older saves loading correctly.

```csharp
public const int NoFins = int.MinValue
```

Marks a save with no money in it. No balance can be this low.

```csharp
public const float NoReputation = -1f
```

Marks a save from before the shop had a reputation.

```csharp
public int version
```

```csharp
public string savedAtUtc
```

```csharp
public int day
```

```csharp
public float elapsed
```

```csharp
public int fins
```

The business's money in cents, negative for a debt, or `NoFins` in a save from before money.

```csharp
public float usedElectricity
```

Cents of electricity used so far in the day, still to be billed.

```csharp
public float usedWater
```

Cents of water used so far in the day, still to be billed.

```csharp
public bool shopOpen
```

```csharp
public float reputation
```

```csharp
public List<int> upgrades
```

The shop's upgrade levels, indexed by `Shop.Upgrades.UpgradeKind`.

```csharp
public List<SavedPlaceable> placed
```

```csharp
public List<SavedCrate> crates
```

```csharp
public SavedDelivery delivery
```

```csharp
public SavedFishRequest fishRequest
```

```csharp
public List<SavedBucket> buckets
```

```csharp
public List<SavedPrice> prices
```

```csharp
public List<SavedDirt> dirt
```

```csharp
public List<SavedBreedingTank> breeding
```

```csharp
public SavedHiring hiring
```

```csharp
public List<string> unpaidProducts
```

Products customers had taken but not paid for, to go back on the shelves.

```csharp
public List<SavedFish> unpaidFish
```

Fish customers had been handed but not paid for.

**Methods**

```csharp
public void Upgrade()
```

Brings a save written by an older version up to date.

## SaveSlotRows

```csharp
public class SaveSlotRows
```

Source: [SaveSlotRows.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveSlotRows.cs)

The save slots on the host screen. Anything that would lose a save asks for a second click.

**Constructors**

```csharp
public SaveSlotRows(VisualElement root, SaveStore store, Action<int, bool> play)
```

- `root`: Holds elements named slot1Label, slot1Continue, slot1New, slot1Delete and so on.
- `store`: Where the saves are.
- `play`: Hosts a slot; the flag asks for a new game.

**Methods**

```csharp
public void Refresh()
```

Matches the rows to the files.

```csharp
public Button First()
```

The button most likely wanted: the first one that plays a slot, or null if no save can be read.

## SaveStore

```csharp
public class SaveStore
```

Source: [SaveStore.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveStore.cs)

The save files, one per slot, in a folder.

**Fields**

```csharp
public const int SlotCount = 3
```

**Constructors**

```csharp
public SaveStore(string folder)
```

**Methods**

```csharp
public string PathOf(int slot)
```

The file of a slot, numbered from 1.

```csharp
public SlotState Read(int slot, out SaveData data)
```

Reads a slot. The data is only given for `SlotState.Used`.

```csharp
public void Write(int slot, SaveData data, bool backUp)
```

Writes a slot. The old file is only replaced once the new one is complete.

- `slot`: Numbered from 1.
- `data`: What to save. Its version and time are filled in.
- `backUp`: Whether to keep the file being replaced, with a .bak ending.

```csharp
public void Delete(int slot)
```

## SavedAquascape

```csharp
public class SavedAquascape
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

A display tank's contents.

**Fields**

```csharp
public string substrate
```

```csharp
public string light
```

```csharp
public byte[] heights
```

The ground's grid of heights.

```csharp
public byte[] paint
```

The moss and grass painted on it, on the same grid. Missing from older saves.

```csharp
public List<SavedPiece> pieces
```

```csharp
public float dirt
```

```csharp
public List<SavedFish> fish
```

```csharp
public SavedFeeding feeding
```

## SavedBreedingTank

```csharp
public class SavedBreedingTank
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

A tank in one spot of the breeding room.

**Fields**

```csharp
public int spot
```

```csharp
public float dirt
```

```csharp
public List<SavedFish> fish
```

```csharp
public SavedFeeding feeding
```

## SavedBucket

```csharp
public class SavedBucket
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

One player's caught fish, personal upgrades and Fishdex.

**Fields**

```csharp
public string player
```

```csharp
public List<SavedFish> fish
```

```csharp
public List<SavedDexEntry> fishdex
```

```csharp
public List<int> upgrades
```

This player's upgrade levels, indexed by `Shop.Upgrades.UpgradeKind`.

## SavedCrate

```csharp
public class SavedCrate
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

**Fields**

```csharp
public string product
```

```csharp
public int count
```

```csharp
public Vector3 position
```

```csharp
public float yaw
```

```csharp
public bool held
```

Being carried, so its position is not somewhere it can rest.

## SavedDelivery

```csharp
public class SavedDelivery
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

Stock ordered and not yet unloaded. Missing from older saves, which have none.

**Fields**

```csharp
public List<string> pending
```

Products ordered whose crates have not reached the yard, by asset name.

```csharp
public bool truckParked
```

A truck was in the yard. The crates on it are saved with the others.

## SavedDexEntry

```csharp
public class SavedDexEntry
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

A species a player has caught, for their Fishdex.

**Fields**

```csharp
public string species
```

```csharp
public int caught
```

```csharp
public float best
```

```csharp
public bool rare
```

## SavedDirt

```csharp
public class SavedDirt
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

Something standing on the shop floor, with what it holds.

**Fields**

```csharp
public Vector3 position
```

```csharp
public float yaw
```

```csharp
public int amount
```

## SavedFeeding

```csharp
public class SavedFeeding
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

When a tank was last fed. Missing from older saves, which leave it unfed and unsettled.

**Fields**

```csharp
public int fedKey
```

The feeding window it was last fed in.

```csharp
public int settled
```

The first feeding window not yet counted as missed.

## SavedFish

```csharp
public class SavedFish
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

**Fields**

```csharp
public string species
```

```csharp
public float baseQuality
```

```csharp
public float condition
```

```csharp
public float conditionLost
```

```csharp
public bool mutated
```

## SavedFishRequest

```csharp
public class SavedFishRequest
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

The fish a collector in town is waiting for. Missing from older saves, which start with a new request.

**Fields**

```csharp
public bool recorded
```

Whether this save has a record of the request at all.

```csharp
public string fish
```

The species asked for, by asset name, or empty when nothing is being asked for.

```csharp
public int dueDay
```

```csharp
public int nextOffer
```

The first day a new request may be asked.

## SavedHiring

```csharp
public class SavedHiring
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

The job listing, applicant or hired worker.

**Fields**

```csharp
public int stage
```

A `Shop.Staff.HiringStage`.

```csharp
public string name
```

```csharp
public string message
```

```csharp
public int wage
```

```csharp
public int startDay
```

```csharp
public float replyIn
```

Seconds until someone replies to the listing.

## SavedPiece

```csharp
public class SavedPiece
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

A rock or plant in a display tank.

**Fields**

```csharp
public string item
```

```csharp
public Vector2 position
```

```csharp
public float yaw
```

Only read from saves made before pieces could be tipped.

```csharp
public Quaternion rotation
```

```csharp
public float size
```

```csharp
public int variant
```

**Methods**

```csharp
public Quaternion Facing()
```

Which way it was turned.

## SavedPlaceable

```csharp
public class SavedPlaceable
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

**Fields**

```csharp
public string item
```

```csharp
public Vector3 position
```

```csharp
public float yaw
```

```csharp
public List<SavedSpot> stock
```

```csharp
public List<SavedTank> tanks
```

```csharp
public SavedAquascape aquascape
```

Filled only for a display tank.

## SavedPrice

```csharp
public class SavedPrice
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

A price the players set for a product or species.

**Fields**

```csharp
public string item
```

```csharp
public int price
```

## SavedSpot

```csharp
public class SavedSpot
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

Products in one spot of a product shelf.

**Fields**

```csharp
public int spot
```

```csharp
public string product
```

```csharp
public int count
```

## SavedTank

```csharp
public class SavedTank
```

Source: [SaveData.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveData.cs)

A tank in one slot of a tank shelf.

**Fields**

```csharp
public int slot
```

```csharp
public string item
```

```csharp
public float dirt
```

```csharp
public List<SavedFish> fish
```

```csharp
public SavedFeeding feeding
```

## SlotState

```csharp
public enum SlotState
```

Source: [SaveStore.cs](../../Assets/CatQuarium/Scripts/Core/Save/SaveStore.cs)

What a save slot holds.

**Values**

```csharp
Empty
```

```csharp
Used
```

```csharp
Unreadable
```
