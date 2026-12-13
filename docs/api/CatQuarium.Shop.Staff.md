# CatQuarium.Shop.Staff

[API index](README.md)

## HiringStage

```csharp
public enum HiringStage : byte
```

Source: [HiringState.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/HiringState.cs)

How far the search for a worker has got. Saved by number, so only add to the end.

**Values**

```csharp
None
```

No listing and no worker.

```csharp
Listed
```

A listing is up, waiting for a reply.

```csharp
Applied
```

Someone has replied and awaits an answer.

```csharp
Hired
```

## HiringState

```csharp
public struct HiringState
```

Source: [HiringState.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/HiringState.cs)

The job listing, the applicant or the worker. Each step does nothing unless it makes sense from where things stand, so a request that arrives late or twice is harmless.

**Fields**

```csharp
public HiringStage Stage
```

```csharp
public string Name
```

```csharp
public string Message
```

```csharp
public int Wage
```

Cents a day.

```csharp
public int StartDay
```

The first day of work. Set on hiring.

```csharp
public int Number
```

Counts the applicants, so an answer meant for an earlier one is ignored.

**Methods**

```csharp
public bool Post()
```

```csharp
public bool Withdraw()
```

```csharp
public bool Apply(string name, string message, int wage)
```

```csharp
public bool Accept(int number, int today)
```

Hires the applicant, to start the day after `today`.

```csharp
public bool Decline(int number)
```

Turns the applicant down. The listing stays up.

```csharp
public bool Dismiss()
```

```csharp
public bool HasStarted(int today)
```

Whether there is a worker whose first day has come.

```csharp
public int WageDue(int today)
```

What is owed for a day, in cents.

## ShopHiring

```csharp
public class ShopHiring : NetworkBehaviour
```

Source: [ShopHiring.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/ShopHiring.cs)

The shop's job listing and hired worker, shared by everyone. The host brings in applicants, sends the worker in each morning and pays them as the day ends. A scene object beside the business's money.

**Properties**

```csharp
public HiringState State { get; }
```

```csharp
public float ReplyIn { get; }
```

Seconds until someone replies to the listing. Host only.

```csharp
public Worker Worker { get; }
```

The worker, while they are about. Host only.

```csharp
public int WageDueToday { get; }
```

Cents of wages that will be due when today ends.

```csharp
public bool HasStarted { get; }
```

Whether the worker's first day has come.

```csharp
public bool IsWorkingHours { get; }
```

Whether it is the part of the day the worker is in.

**Events**

```csharp
public event Action Changed
```

Raised after the listing, applicant or worker changes.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public void SendApplicant()
```

Has someone reply now, putting up a listing first if there is none. Host only.

```csharp
public bool StartShift()
```

Starts the worker today instead of tomorrow, hiring whoever has applied. Host only.

```csharp
public void Restore(HiringState state, float replyIn)
```

Puts back a saved search or worker. Call after the clock has been restored. Host only.

**Network calls**

```csharp
[ServerRpc]
public void RequestPost()
```

Asks the host to put up a job listing.

```csharp
[ServerRpc]
public void RequestWithdraw()
```

Asks the host to take the listing down.

```csharp
[ServerRpc]
public void RequestAccept(int number)
```

Asks the host to hire an applicant.

```csharp
[ServerRpc]
public void RequestDecline(int number)
```

Asks the host to turn an applicant down.

```csharp
[ServerRpc]
public void RequestDismiss()
```

Asks the host to let the worker go. A day already started is paid for.

## Worker

```csharp
public class Worker : NetworkBehaviour
```

Source: [Worker.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/Worker.cs)

The hired cat. It mops the shop floor and cleans tanks, nearest first, and goes home at night. The host moves it; its agent stays off on other machines, which receive its position.

**Properties**

```csharp
public string DisplayName { get; }
```

```csharp
public WorkerActivity Activity { get; }
```

**Events**

```csharp
public event Action Changed
```

Raised after the name or activity changes.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public void Begin(string workerName, Vector3 home)
```

Names the worker and says where it came in. Host only.

```csharp
public void Leave()
```

Sends the worker home, never to return. Host only.

```csharp
public static int NearestTo(Vector3 from, IReadOnlyList<Vector3> positions)
```

The place in a list of positions nearest to one, or -1 if the list is empty.

## WorkerActivity

```csharp
public enum WorkerActivity : byte
```

Source: [Worker.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/Worker.cs)

What the worker is doing, as everyone sees it.

**Values**

```csharp
Walking
```

```csharp
Idle
```

```csharp
Mopping
```

```csharp
CleaningTank
```

```csharp
Leaving
```

## WorkerDisplay

```csharp
public class WorkerDisplay : MonoBehaviour
```

Source: [WorkerDisplay.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/WorkerDisplay.cs)

What can be seen of the worker on every machine: the bubble over its head, and the mop or sponge it works with.

## WorkerSO

```csharp
public class WorkerSO : ScriptableObject
```

Source: [WorkerSO.cs](../../Assets/CatQuarium/Scripts/Shop/Staff/WorkerSO.cs)

Who answers a job listing, what they ask to be paid, and how they work. Times are in seconds.

**Properties**

```csharp
public Vector2 ReplySeconds { get; }
```

```csharp
public Vector2Int WageFins { get; }
```

```csharp
public string[] Names { get; }
```

```csharp
public string[] Messages { get; }
```

```csharp
public float WalkSpeed { get; }
```

```csharp
public float MopSeconds { get; }
```

```csharp
public float CleanTankSeconds { get; }
```

```csharp
public float CleanTankAtDirt { get; }
```
