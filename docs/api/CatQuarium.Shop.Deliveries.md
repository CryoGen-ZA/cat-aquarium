# CatQuarium.Shop.Deliveries

[API index](README.md)

## DeliveryBoard

```csharp
public class DeliveryBoard : NetworkBehaviour, IInteractable
```

Source: [DeliveryBoard.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliveryBoard.cs)

A board on the wall that posts delivery jobs. Players take one, then ride to the door before the time is up.

**Properties**

```csharp
public DeliverySO Config { get; }
```

```csharp
public IReadOnlyList<DeliveryJob> Jobs { get; }
```

```csharp
public int Count { get; }
```

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public override void OnStartServer()
```

**Network calls**

```csharp
[ServerRpc]
public void RequestAccept(int jobId, NetworkConnection sender = null)
```

Asks the host to give a job to the sender.

## DeliveryJob

```csharp
public struct DeliveryJob
```

Source: [DeliveryJob.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliveryJob.cs)

A job on a board.

**Fields**

```csharp
public int Id
```

```csharp
public int Stop
```

Position in `DeliveryStop.All`.

```csharp
public int Pay
```

```csharp
public float Limit
```

## DeliveryMarker

```csharp
public class DeliveryMarker : MonoBehaviour
```

Source: [DeliveryMarker.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliveryMarker.cs)

Shows the courier where their parcel goes: a marker on the screen with the door's name and distance, held at the screen's edge while the door is out of view, and a pillar of light at the door. Lives on the player's HUD, which is only on for this machine's own player.

## DeliveryPanel

```csharp
public class DeliveryPanel : InteractionPanel
```

Source: [DeliveryPanel.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliveryPanel.cs)

The screen of a delivery board: the jobs on it, each with its door, pay and time allowed.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public void Open(DeliveryBoard board)
```

```csharp
protected override void OnClosed()
```

## DeliveryRules

```csharp
public static class DeliveryRules
```

Source: [DeliveryRules.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliveryRules.cs)

The sums behind a delivery job. Pure, so that they can be tested.

**Methods**

```csharp
public static int Pay(DeliverySO config, float distance)
```

What a job pays before any tip, in cents, for a door this far away.

```csharp
public static float TimeLimit(DeliverySO config, float distance)
```

Seconds allowed for a door this far away.

```csharp
public static int Tip(int pay, float elapsed, float limit, float maxTip)
```

The tip, in cents: all of its maximum for an instant delivery, none once the time is up.

```csharp
public static bool IsAtDoor(Vector3 position, Vector3 door, float radius)
```

Whether a bicycle at a position is at a door, ignoring height.

```csharp
public static float FlatDistance(Vector3 from, Vector3 to)
```

Metres between two places, ignoring height.

```csharp
public static Vector2 MarkerPosition(Vector3 viewport, float margin, out bool offScreen)
```

Where on the screen to draw the marker for a place, both in viewport terms (0 to 1, y up). A place out of view, or behind the camera (negative z), is held at the margin in its direction.

```csharp
public static bool IsDelivered(Vector3 parcel, Vector3 door, float radius, bool carriedByCourier, bool onCouriersBicycle)
```

Whether a parcel counts as delivered: at the door, and either carried by the courier or loaded on the bicycle the courier is riding.

```csharp
public static int SecondsLeft(float elapsed, float limit)
```

Whole seconds left, never negative.

```csharp
public static string Clock(int seconds)
```

How a time reads on the screen: 1:05.

## DeliverySO

```csharp
public class DeliverySO : ScriptableObject
```

Source: [DeliverySO.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliverySO.cs)

Tuning for bicycle delivery jobs from the request board.

**Properties**

```csharp
public NetworkObject ParcelPrefab { get; }
```

```csharp
public float PostSeconds { get; }
```

```csharp
public int BoardCapacity { get; }
```

```csharp
public int BasePay { get; }
```

```csharp
public float PayPerMetre { get; }
```

```csharp
public float MinSeconds { get; }
```

```csharp
public float SecondsPerMetre { get; }
```

```csharp
public float MaxTip { get; }
```

```csharp
public float DoorRadius { get; }
```

## DeliveryStop

```csharp
public class DeliveryStop : MonoBehaviour
```

Source: [DeliveryStop.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/DeliveryStop.cs)

A door in town that parcels go to. Place one on the pavement at the door, named for the building.

**Properties**

```csharp
public static IReadOnlyList<DeliveryStop> All { get; }
```

Every enabled one, in the order they came up: the same on every machine, since they are in the scene.

```csharp
public string StopName { get; }
```

The building's name, from the stop's own field or else the building it belongs to.

**Methods**

```csharp
public static DeliveryStop Get(int index)
```

Position in `All`, sorted by name so that every machine agrees on it.

```csharp
public static int IndexOf(DeliveryStop stop)
```

## PlayerDeliveries

```csharp
public class PlayerDeliveries : NetworkBehaviour
```

Source: [PlayerDeliveries.cs](../../Assets/CatQuarium/Scripts/Shop/Deliveries/PlayerDeliveries.cs)

The job one player has taken. The host times it and pays out when the player arrives at the door on a bicycle.

**Properties**

```csharp
public bool HasJob { get; }
```

```csharp
public int StopIndex { get; }
```

```csharp
public DeliverySO Config { get; }
```

```csharp
public bool CanTakeJob { get; }
```

Whether a job can be taken now: none held, and both paws free for the parcel.

**Methods**

```csharp
public override void OnStopServer()
```

```csharp
public bool TryAccept(DeliveryJob job, StockCrate parcel)
```

Gives the player a job and its parcel. Host only; false if they cannot take one.

**Network calls**

```csharp
[ServerRpc]
public void RequestAbandon()
```

Asks the host to drop the job.

```csharp
[TargetRpc]
private void Delivered(FishNet.Connection.NetworkConnection target, int pay, int tip, string stop)
```
