# CatQuarium.Player.Equipment

[API index](README.md)

## EquipmentCatalogSO

```csharp
public class EquipmentCatalogSO : ScriptableObject
```

Source: [EquipmentCatalogSO.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/EquipmentCatalogSO.cs)

All equipment, referred to over the network by position, and the size of the hotbar.

**Properties**

```csharp
public IReadOnlyList<EquipmentSO> Items { get; }
```

```csharp
public int SlotCount { get; }
```

**Methods**

```csharp
public int IndexOf(EquipmentSO item)
```

## EquipmentPickup

```csharp
public partial class EquipmentPickup : NetworkBehaviour, IInteractable
```

Source: [EquipmentPickup.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/EquipmentPickup.cs)

A piece of equipment lying in the world, on a rack or off it.

**Properties**

```csharp
public EquipmentSO Item { get; }
```

```csharp
public int Home { get; }
```

The rack position this item belongs to, or `HotbarSlots.NoHome`.

**Methods**

```csharp
public override void OnStartNetwork()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public static void Spawn(EquipmentSO item, int home, Vector3 position, Quaternion rotation)
```

Puts an item into the world. Host only.

```csharp
public void SetHome(int home)
```

Moves this item to another rack position. Host only.

```csharp
public static bool IsAnyAt(Vector3 position, float tolerance)
```

Whether anything lies within `tolerance` of a point.

```csharp
public static bool TryFind(int home, out EquipmentPickup found)
```

Finds the item belonging to a rack position, unless it is in someone's hotbar.

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

## EquipmentRack

```csharp
public class EquipmentRack : MonoBehaviour
```

Source: [EquipmentRack.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/EquipmentRack.cs)

Puts equipment out on its spots when the host starts, and brings strays back.

**Properties**

```csharp
public int SpotCount { get; }
```

**Methods**

```csharp
public EquipmentSO ItemAt(int spot)
```

What belongs on a spot.

```csharp
public Vector3 GetSpot(int spot)
```

```csharp
public RackItemState GetState(int spot)
```

Whether a position's item is on it, lying elsewhere, or in a player's hotbar.

```csharp
public void Recall(int spot)
```

Brings a position's item back from wherever it lies. Host only; does nothing if it is held.

```csharp
public bool CanHang(int spot, EquipmentSO item)
```

Whether an item can be put back on a position: it is for that kind of item, and nothing rests on it.

```csharp
public void Hang(int spot, int oldHome)
```

Puts an item taken out of a hotbar on a position that `CanHang` allows, which becomes its home. Whatever belonged there belongs to `oldHome` from now on. Host only.

## EquipmentSO

```csharp
public class EquipmentSO : ScriptableObject
```

Source: [EquipmentSO.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/EquipmentSO.cs)

A tool a player can keep in their hotbar.

**Properties**

```csharp
public string DisplayName { get; }
```

```csharp
public Sprite Icon { get; }
```

```csharp
public NetworkObject WorldPrefab { get; }
```

## HotbarHud

```csharp
public class HotbarHud : MonoBehaviour
```

Source: [HotbarHud.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/HotbarHud.cs)

The row of hotbar slots on screen.

## HotbarSlots

```csharp
public class HotbarSlots
```

Source: [HotbarSlots.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/HotbarSlots.cs)

Fixed numbered slots. The first is empty paws and never holds anything; removing leaves a gap, so the other items keep their keys. Each item keeps the home it came with, if any.

**Fields**

```csharp
public const int PawsSlot = 0
```

```csharp
public const int Empty = -1
```

```csharp
public const int NoHome = -1
```

**Constructors**

```csharp
public HotbarSlots(int count)
```

**Properties**

```csharp
public int Count { get; }
```

**Methods**

```csharp
public int Get(int slot)
```

```csharp
public bool TryAdd(int item, int home = NoHome)
```

Puts an item in the first free slot.

```csharp
public void ReplaceHome(int from, int to)
```

Gives the item whose home is `from` a new one, if it is in these slots.

```csharp
public bool TryTake(int slot, out int item, out int home)
```

Removes and returns what a slot holds.

## PlayerHotbar

```csharp
public class PlayerHotbar : NetworkBehaviour
```

Source: [PlayerHotbar.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/PlayerHotbar.cs)

A player's equipment slots. The owner chooses a slot; the host decides what the slots hold.

**Properties**

```csharp
public int SlotCount { get; }
```

```csharp
public int Selected { get; }
```

```csharp
public bool IsFull { get; }
```

```csharp
public EquipmentSO Equipped { get; }
```

What the paws hold right now: nothing while they are busy with something else.

**Events**

```csharp
public event Action Changed
```

Raised after the slots, the selection or the use of the paws changes.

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
public EquipmentSO GetItem(int slot)
```

```csharp
public void RequestHang(int spot)
```

Asks the host to put the chosen item back on a rack position.

```csharp
public void ReplaceHome(int from, int to)
```

Changes where an item in this hotbar belongs. Host only.

**Network calls**

```csharp
[ServerRpc]
public void RequestPickUp(EquipmentPickup pickup)
```

Asks the host for an item lying in the world.

```csharp
[ServerRpc]
public void RequestRecall(int spot)
```

Asks the host to bring a rack position's item back to it.

```csharp
[ServerRpc]
private void RequestHang(int slot, int spot)
```

```csharp
[ServerRpc]
private void RequestSelect(int slot)
```

```csharp
[ServerRpc]
private void RequestDrop(int slot, Vector3 point)
```

## RackItemState

```csharp
public enum RackItemState
```

Source: [EquipmentRack.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/EquipmentRack.cs)

Where a rack position's item is.

**Values**

```csharp
Home
```

```csharp
Away
```

```csharp
Held
```

## RackSlot

```csharp
public class RackSlot : MonoBehaviour, IInteractable
```

Source: [RackSlot.cs](../../Assets/CatQuarium/Scripts/Player/Equipment/RackSlot.cs)

One position on a rack, aimed at to put an item back on it or to call its item back.

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```
