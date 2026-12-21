# CatQuarium.Environment.Npc

[API index](README.md)

## CollectorSpawner

```csharp
public class CollectorSpawner : NetworkBehaviour
```

Source: [CollectorSpawner.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/CollectorSpawner.cs)

Now and then sends the fish collector to the shop, the way customers come, and sends them back on the day an accepted request is due, whether or not the shop is open. Host only.

**Methods**

```csharp
public bool Spawn()
```

Sends the collector now, unless they are already here. Host only.

## CollectorVisitor

```csharp
public class CollectorVisitor : NetworkBehaviour, IInteractable, IDialogueHost
```

Source: [CollectorVisitor.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/CollectorVisitor.cs)

The fish collector, arriving like a customer: they walk into the shop, wait for someone to talk to them, then go. Accepting their request sends them off; on the day it is due they come back and wait for the fish until the day ends. The host moves them (the agent is off elsewhere); the request itself lives in `FishRequestLedger`.

**Properties**

```csharp
public FishRequestSO Config { get; }
```

```csharp
public FishSO Species { get; }
```

```csharp
public int DueDay { get; }
```

```csharp
public int Today { get; }
```

```csharp
public bool CanBeFilled { get; }
```

```csharp
public bool Accepted { get; }
```

```csharp
public bool CanTalk { get; }
```

Turns false when what they want changes under the conversation, such as another player accepting.

**Methods**

```csharp
public int RewardFor(FishCatch fishCatch)
```

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public string Resolve(string token)
```

```csharp
public void OnDialogueEvent(string eventName, PlayerInteractor who)
```

**Network calls**

```csharp
[ServerRpc]
public void RequestAccept(NetworkConnection sender = null)
```

Asks the host to take the request on for the sender; the collector then leaves until it is due.

```csharp
[ServerRpc]
public void RequestHandOver(int bucketIndex, FishRecord expected, NetworkConnection sender = null)
```

Asks the host to give the fish at a position in the sender's bucket to the collector.

## FishRequestLedger

```csharp
public class FishRequestLedger : NetworkBehaviour
```

Source: [FishRequestLedger.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/FishRequestLedger.cs)

The fish the collector is asking for and by when. The collector visits the shop now and then; the host offers a request when they show up. Once a player accepts it, the deadline is kept in days and the collector comes back on that day; an offer nobody accepts is dropped. Nothing here moves: see `CollectorVisitor`.

**Properties**

```csharp
public FishRequestSO Config { get; }
```

```csharp
public bool HasRequest { get; }
```

```csharp
public FishSO Species { get; }
```

The fish asked for, or null.

```csharp
public int DueDay { get; }
```

```csharp
public bool Accepted { get; }
```

Whether a player has taken the request on.

```csharp
public int Today { get; }
```

The day on any machine.

```csharp
public bool CanBeFilled { get; }
```

```csharp
public bool OfferDue { get; }
```

Whether a new request may be asked now (none open, and the gap since the last has passed).

**Methods**

```csharp
public int RewardFor(FishCatch fishCatch)
```

What a fish pays, in cents.

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public void Restore(string speciesName, int dueDay, int nextOffer)
```

Puts back a saved request, or none. Host only.

```csharp
public (string species, int dueDay, int nextOffer) Snapshot()
```

What to save: the accepted request's fish by name, or empty, the due day and the first day of the next request.

```csharp
public void OfferIfDue()
```

Asks for a fish if nothing is being asked for and it is time. Host only.

```csharp
public bool Accept()
```

Takes on the request being offered; the days to fill it count from now. Host only.

```csharp
public void DropIfNotAccepted()
```

Forgets an offer nobody took on; another is made after the usual gap. Host only.

```csharp
public bool TryFill(PlayerFishBucket bucket, int bucketIndex, FishRecord expected)
```

Takes the fish at a position in a player's bucket and pays for it, if it is the one asked for. Host only.

## FishRequestRules

```csharp
public static class FishRequestRules
```

Source: [FishRequestRules.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/FishRequestRules.cs)

The rules for a fish request: which fish may be asked for, how long a request lasts and what it pays. Pure, so that it can be tested.

**Methods**

```csharp
public static FishSO Pick(IReadOnlyList<FishSO> fish, int weakestRod, float roll)
```

Picks a fish to ask for. Only a fish with a rod limit is asked for, and only one the weakest rod among the players can still catch, so the request can always be filled.

- `fish`: Every species.
- `weakestRod`: The lowest rod upgrade level any player has.
- `roll`: Random value from 0 to 1.
- Returns: A species, or null if there is none.

```csharp
public static bool ShouldVisit(float chance, float roll, bool alreadyHere, bool shopOpen, bool offerDue)
```

Whether the collector drops by with a new request at a check: only when one is due (none is open), the shop is open and they are not already about.

```csharp
public static bool ShouldReturn(bool accepted, int today, int dueDay, bool alreadyHere)
```

Whether the collector comes back for an accepted request: on the day it is due, if not already about.

```csharp
public static int Reward(int saleValue, float multiplier)
```

What a request pays, in cents, for a fish worth this much.

```csharp
public static int DueDay(int offeredOn, int deadlineDays)
```

The last day a request given on a day can be filled.

```csharp
public static bool IsOpen(int today, int dueDay)
```

Whether a request due on a day can still be filled on another. The due day itself counts.

```csharp
public static int DaysLeft(int today, int dueDay)
```

Days left after today: 0 means today is the last.

```csharp
public static int NextOffer(int endedOn, int cooldownDays)
```

The first day a new request may be asked, after one ended on a day.

## FishRequestSO

```csharp
public class FishRequestSO : ScriptableObject
```

Source: [FishRequestSO.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/FishRequestSO.cs)

What a fish-collecting townsperson asks for, how long they give you and what they pay.

**Properties**

```csharp
public float VisitChance { get; }
```

```csharp
public float CheckSeconds { get; }
```

```csharp
public float VisitSeconds { get; }
```

```csharp
public string NpcName { get; }
```

```csharp
public DialogueSO Offer { get; }
```

```csharp
public DialogueSO Waiting { get; }
```

```csharp
public DialogueSO Due { get; }
```

```csharp
public DialogueSO NothingNeeded { get; }
```

```csharp
public int DeadlineDays { get; }
```

```csharp
public float RewardMultiplier { get; }
```

```csharp
public int CooldownDays { get; }
```

## RequestPanel

```csharp
public class RequestPanel : InteractionPanel
```

Source: [RequestPanel.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/RequestPanel.cs)

The screen for choosing which fish to hand to a fish-collecting townsperson.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public void Open(CollectorVisitor npc)
```

Shows the fish the player could hand over, unless another screen is open.

```csharp
protected override void OnClosed()
```

## ShopNpc

```csharp
public class ShopNpc : MonoBehaviour, IInteractable, IDialogueHost
```

Source: [ShopNpc.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/ShopNpc.cs)

A shopkeeper who stands in a town shop and talks. It is part of the scene on every machine and keeps no state that others need to see, so it uses no network object.

**Properties**

```csharp
public ShopNpcSO Config { get; }
```

```csharp
public bool CanTalk { get; }
```

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public string Resolve(string token)
```

```csharp
public void OnDialogueEvent(string eventName, PlayerInteractor who)
```

## ShopNpcSO

```csharp
public class ShopNpcSO : ScriptableObject
```

Source: [ShopNpcSO.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/ShopNpcSO.cs)

Who stands in a town shop and what they say.

**Properties**

```csharp
public DialogueCharacterSO Character { get; }
```

```csharp
public DialogueSO Dialogue { get; }
```

## TownNpc

```csharp
public class TownNpc : NetworkBehaviour
```

Source: [TownNpc.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/TownNpc.cs)

A cat that walks to a spot in the town, pauses, and picks another. It never goes into the shop. The host moves it; its agent stays off on other machines, which receive its position.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public static Vector3 PointInCircle(Vector3 centre, float radius, float angle, float reach)
```

A point on a flat circle, spread evenly over its area.

- `angle`: Fraction of a full turn, from 0 to 1.
- `reach`: From 0 to 1.

## TownNpcSO

```csharp
public class TownNpcSO : ScriptableObject
```

Source: [TownNpcSO.cs](../../Assets/CatQuarium/Scripts/Environment/Npc/TownNpcSO.cs)

The townsfolk and how they wander. Distances are in metres.

**Properties**

```csharp
public float WalkSpeed { get; }
```

```csharp
public Vector2 PauseSeconds { get; }
```

```csharp
public float WanderRadius { get; }
```
