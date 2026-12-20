# CatQuarium.Aquatics.Fishing

[API index](README.md)

## CatchBanner

```csharp
public sealed class CatchBanner
```

Source: [CatchBanner.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/CatchBanner.cs)

A banner in the middle of the screen announcing a catch, with the fish turning slowly beside the text. The fish is drawn by a small camera far from the world and shown through a render texture.

**Constructors**

```csharp
public CatchBanner(VisualElement root)
```

**Properties**

```csharp
public bool Visible { get; }
```

Whether the banner is on screen.

**Methods**

```csharp
public void Show(FishCatch fishCatch)
```

Announces a catch, replacing any banner already showing.

```csharp
public void Tick(float deltaTime)
```

Turns the fish; call every frame.

```csharp
public void Dispose()
```

Frees the camera and texture.

## FishBucketStore

```csharp
public class FishBucketStore : MonoBehaviour
```

Source: [FishBucketStore.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishBucketStore.cs)

The host's copy of every player's fish, Fishdex and personal upgrade levels. Lives on the NetworkManager, which outlasts scene loads, so they do too. A player who disconnects has both kept for when they return, under the id they gave.

**Methods**

```csharp
public Inventory<FishCatch> For(int clientId, int capacity)
```

Gets a player's bucket, creating an empty one the first time.

```csharp
public Fishdex DexFor(int clientId)
```

A player's Fishdex, empty the first time. The same one each call.

```csharp
public int[] LevelsFor(int clientId)
```

A player's upgrade levels by kind, all zero the first time. The same array each call.

```csharp
public void Identify(int clientId, string player)
```

Names a connected player, giving back anything kept for that name. Ignored if another connected player already has it.

```csharp
public void Keep(string player, List<FishCatch> fish, IReadOnlyList<int> levels = null, Fishdex dex = null)
```

Holds fish, upgrade levels and a Fishdex for a player who is not here.

```csharp
public IEnumerable<(string player, IReadOnlyList<FishCatch> fish, int[] levels, Fishdex dex)> All()
```

Every named player's fish, upgrade levels and Fishdex, whether they are here or not.

```csharp
public void Remove(int clientId)
```

Lets a player go, keeping the fish and upgrades of a named one.

```csharp
public void Clear()
```

Forgets everyone's fish and upgrades.

## FishCatch

```csharp
public readonly struct FishCatch
```

Source: [FishCatch.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishCatch.cs)

One caught fish. Its quality multiplies what it sells for: 1 plus its base quality, condition and mutation.

**Fields**

```csharp
public readonly FishSO Species
```

```csharp
public readonly float BaseQuality
```

From 0 (normal) to 1 (great). Fixed for life.

```csharp
public readonly float Condition
```

From -1 to 1, by how well it has been kept.

```csharp
public readonly float ConditionLost
```

All the condition it has ever lost, which comes off the best it can reach.

```csharp
public readonly bool Mutated
```

A rare colour.

**Constructors**

```csharp
public FishCatch(FishSO species, float baseQuality = 0f, bool mutated = false, float condition = 0f, float conditionLost = 0f)
```

**Properties**

```csharp
public float Multiplier { get; }
```

```csharp
public float BestCondition { get; }
```

**Methods**

```csharp
public FishCatch WithConditionChange(float change)
```

The same fish after its condition rises, or falls with a negative change.

```csharp
public int SaleValue(int price)
```

What it sells for, in cents, at its species' price in cents.

```csharp
public string Describe()
```

How the fish reads in a list.

## FishLook

```csharp
public static class FishLook
```

Source: [FishLook.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishLook.cs)

Makes a stand-in fish look like a species. The stand-in is a few plain shapes, which are tinted, or swapped for the species' own model if it has one.

**Fields**

```csharp
public const string ModelName = "Model"
```

The child holding a species' model, once one has been shown.

**Methods**

```csharp
public static void Dress(Transform fish, FishSO species, bool mutated, float modelLength, MaterialPropertyBlock block)
```

Dresses a stand-in.

- `fish`: The object holding the plain shapes as its children.
- `species`: What it should look like.
- `mutated`: Whether it has the rare colour.
- `modelLength`: How long to make a model, in the stand-in's own units.
- `block`: Scratch space for the tint.

## FishPreview

```csharp
public sealed class FishPreview
```

Source: [FishPreview.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishPreview.cs)

A fish turning slowly in front of its own small camera, far from the world, drawn to a texture for the screen. Each one needs a place of its own, well apart from the others.

**Constructors**

```csharp
public FishPreview(string name, Vector3 position)
```

**Properties**

```csharp
public RenderTexture Texture { get; }
```

```csharp
public bool Active { get; set; }
```

Whether it is being drawn.

**Methods**

```csharp
public void Show(FishSO species, bool mutated)
```

Changes which fish is drawn, and starts drawing it.

```csharp
public void Tick(float deltaTime)
```

Turns the fish; call every frame.

```csharp
public void Dispose()
```

Frees the camera and texture.

## FishRarity

```csharp
public enum FishRarity
```

Source: [FishSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishSO.cs)

Which fishing rod a species needs: each step up takes one more rod upgrade.

**Values**

```csharp
Common
```

```csharp
Rare
```

```csharp
Epic
```

```csharp
Legendary
```

## FishRecord

```csharp
public struct FishRecord
```

Source: [FishRecord.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishRecord.cs)

A caught fish as sent over the network: assets are referred to by their position in the fish list.

**Fields**

```csharp
public int Species
```

```csharp
public float BaseQuality
```

```csharp
public float Condition
```

```csharp
public float ConditionLost
```

```csharp
public bool Mutated
```

**Methods**

```csharp
public static FishRecord From(FishCatch fishCatch, FishingSO config)
```

```csharp
public static void Mirror(IReadOnlyList<FishCatch> source, SyncList<FishRecord> target, FishingSO config)
```

Replaces a synced list with the contents of a host-side one.

```csharp
public FishCatch ToCatch(FishingSO config)
```

```csharp
public bool Matches(FishRecord other)
```

Guards requests by position: the list may have changed since the player saw it. Condition is left out, as it drifts while a request is on its way.

## FishSO

```csharp
public class FishSO : ScriptableObject, ISellable
```

Source: [FishSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishSO.cs)

A catchable fish species.

**Properties**

```csharp
public string DisplayName { get; }
```

```csharp
public string Description { get; }
```

```csharp
public Texture2D SideImage { get; }
```

A side view with a transparent background that the model is made from, or null.

```csharp
public float Thickness { get; }
```

How wide the model is at its widest, as a share of its length.

```csharp
public bool FacesLeft { get; }
```

Whether the fish in the picture has its nose to the left.

```csharp
public Mesh Model { get; }
```

```csharp
public Material ModelMaterial { get; }
```

```csharp
public bool HasModel { get; }
```

```csharp
public WaterType Water { get; }
```

```csharp
public FishRarity Rarity { get; }
```

```csharp
public float RarityWeight { get; }
```

```csharp
public int MaxRodLevel { get; }
```

```csharp
public bool HasRodLimit { get; }
```

Whether only the weaker rods can catch it.

```csharp
public float Strength { get; }
```

```csharp
public int DefaultPrice { get; }
```

```csharp
public string PriceKey { get; }
```

```csharp
public Color MutantColour { get; }
```

```csharp
public int TankSpace { get; }
```

```csharp
public float Size { get; }
```

```csharp
public Color Colour { get; }
```

```csharp
public bool IsSaltwater { get; }
```

## FishSwimming

```csharp
public class FishSwimming
```

Source: [FishSwimming.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishSwimming.cs)

How fish swim in a tank: slowly, with a short sprint now and then.

**Properties**

```csharp
public float CruiseSpeed { get; }
```

```csharp
public float SprintStrength { get; }
```

**Methods**

```csharp
public float Sprint(float time, int fish)
```

How hard a fish is sprinting: 0 while cruising, rising to 1 and back over a sprint.

- `time`: Seconds since any fixed moment.
- `fish`: Which fish, so that they don't all dart together.

```csharp
public float Speed(float sprint)
```

The speed of a fish that is sprinting this hard.

## Fishdex

```csharp
public class Fishdex
```

Source: [Fishdex.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/Fishdex.cs)

Every species one player has caught on the line. The host keeps it.

**Properties**

```csharp
public IReadOnlyDictionary<FishSO, FishdexEntry> Entries { get; }
```

**Events**

```csharp
public event Action Changed
```

Raised after an entry changes.

**Methods**

```csharp
public void Record(FishCatch fishCatch)
```

```csharp
public void Unlock(FishSO species)
```

Counts a species as caught once, unless it already is.

```csharp
public void Remove(FishSO species)
```

Forgets a species.

```csharp
public void Add(FishSO species, FishdexEntry entry)
```

Adds what is known from elsewhere to what is already here.

```csharp
public static string RodNeeded(FishRarity rarity, int maxRodLevel, IReadOnlyList<UpgradeTier> rodTiers)
```

Which rod takes a species, in the names of the rod upgrades.

- `maxRodLevel`: The best rod upgrade level that can catch it, or -1 for no limit.

## FishdexEntry

```csharp
public readonly struct FishdexEntry
```

Source: [Fishdex.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/Fishdex.cs)

What one player knows of a species they have caught.

**Fields**

```csharp
public readonly int Caught
```

```csharp
public readonly float Best
```

The highest quality any of them was worth when caught.

```csharp
public readonly bool Rare
```

Whether one of them had the rare colour.

**Constructors**

```csharp
public FishdexEntry(int caught, float best, bool rare)
```

## FishdexRecord

```csharp
public struct FishdexRecord
```

Source: [Fishdex.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/Fishdex.cs)

A Fishdex entry as sent over the network, with the species by its position in the fish list.

**Fields**

```csharp
public int Species
```

```csharp
public int Caught
```

```csharp
public float Best
```

```csharp
public bool Rare
```

**Methods**

```csharp
public FishdexEntry ToEntry()
```

## FishingController

```csharp
public class FishingController : NetworkBehaviour
```

Source: [FishingController.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingController.cs)

One player's fishing. The owner runs the rules and the bobber, so it answers input at once. The host is told of catches, and passes on what other players need to draw the line.

**Properties**

```csharp
public FishingState State { get; }
```

```csharp
public bool IsFishPulling { get; }
```

```csharp
public float CastCharge { get; }
```

Known to the owner only.

```csharp
public float Tension { get; }
```

Known to the owner only.

```csharp
public float PullAngle { get; }
```

Direction the hooked fish pulls, in radians: 0 is right and a quarter turn is up. Known to the owner only.

```csharp
public bool IsFishTired { get; }
```

Known to the owner only.

```csharp
public bool CanFish { get; }
```

Whether the rod is in the player's paws.

**Events**

```csharp
public event Action<FishingState> StateChanged
```

Raised on the owner only.

```csharp
public event Action<bool> PullChanged
```

Raised on the owner only.

```csharp
public event Action<FishCatch> Caught
```

Raised on the owner only.

```csharp
public event Action<LossReason> Lost
```

Raised on the owner only.

```csharp
public event Action CanFishChanged
```

Raised when `CanFish` may have changed.

**Methods**

```csharp
public override void OnStartNetwork()
```

Registers this rod for shared hotspot placement and cast scoring.

```csharp
public override void OnStopNetwork()
```

Stops other rods from considering this player's patch.

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopClient()
```

**Network calls**

```csharp
[ServerRpc]
private void ReportView(FishingState state, bool pulling, Vector3 bobberPosition, Vector2 fight)
```

```csharp
[ServerRpc]
private void StoreCatch(FishRecord record, FishingController source, Vector3 spotPosition)
```

## FishingHotspot

```csharp
public struct FishingHotspot
```

Source: [FishingHotspot.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingHotspot.cs)

A shared patch on one water surface. Zero water means no active patch.

**Fields**

```csharp
public Vector3 Position
```

World position at the surface.

```csharp
public WaterType Water
```

Which water the cast must land in.

```csharp
public bool Golden
```

Whether mutation odds are increased.

**Methods**

```csharp
public HotspotHit Score(Vector3 point, WaterType water, float radius)
```

Scores the horizontal landing distance, independent of the surface swell.

## FishingHud

```csharp
public class FishingHud : MonoBehaviour
```

Source: [FishingHud.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingHud.cs)

Shows prompts, cast power, line tension and catch results.

## FishingSO

```csharp
public class FishingSO : ScriptableObject
```

Source: [FishingSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingSO.cs)

Tuning for casting, biting and reeling. Tension and progress both run from 0 to 1.

**Properties**

```csharp
public float MinCastSpeed { get; }
```

```csharp
public float MaxCastSpeed { get; }
```

```csharp
public float ChargeTime { get; }
```

```csharp
public float CastLift { get; }
```

```csharp
public float CastGravity { get; }
```

```csharp
public float MaxLineLength { get; }
```

```csharp
public Vector2 BiteDelay { get; }
```

```csharp
public float HookWindow { get; }
```

```csharp
public float StartTension { get; }
```

```csharp
public float MinCastDistance { get; }
```

```csharp
public float CatchDistance { get; }
```

```csharp
public float DragLimit { get; }
```

```csharp
public float ReelSpeed { get; }
```

```csharp
public float ActiveReelSpeed { get; }
```

```csharp
public float DragSpeed { get; }
```

```csharp
public float TautStrain { get; }
```

```csharp
public float TensionRise { get; }
```

```csharp
public float ReelStrain { get; }
```

```csharp
public float PullTensionMultiplier { get; }
```

```csharp
public float TensionFall { get; }
```

```csharp
public Vector2 PullChangeInterval { get; }
```

```csharp
public float MinFightTime { get; }
```

```csharp
public float MaxFightTime { get; }
```

```csharp
public float BaseStaminaDrain { get; }
```

Stamina lost per second whatever the player does: just enough to tire any fish by the maximum fight time.

```csharp
public float StaminaDrain { get; }
```

```csharp
public float StaminaRecover { get; }
```

```csharp
public float TiredThreshold { get; }
```

```csharp
public float RecoveredThreshold { get; }
```

```csharp
public float MaxBendDegrees { get; }
```

```csharp
public float HandReach { get; }
```

```csharp
public float HandTurnDegrees { get; }
```

```csharp
public float HandSmoothTime { get; }
```

```csharp
public float SwimRadius { get; }
```

```csharp
public float SwimSpeed { get; }
```

```csharp
public float TiredSwimFactor { get; }
```

```csharp
public float RestSwimFactor { get; }
```

```csharp
public float MutationChance { get; }
```

```csharp
public int BucketCapacity { get; }
```

Fish a bucket holds before any upgrade.

```csharp
public IReadOnlyList<FishSO> Fish { get; }
```

```csharp
public FishSwimming Swimming { get; }
```

**Methods**

```csharp
public int IndexOf(FishSO species)
```

Position of a species in `Fish`, or -1.

```csharp
public FishSO PickFish(WaterType water, float roll, FishRarity best = FishRarity.Common, int rodLevel = 0)
```

Picks a fish living in the given water, weighted by rarity.

- `water`: The water the line is in.
- `roll`: Random value from 0 to 1.
- `best`: The rarest kind the angler's rod can take.
- `rodLevel`: The angler's rod upgrade level.
- Returns: The fish, or null if nothing the rod can take lives in that water.

## FishingSession

```csharp
public class FishingSession
```

Source: [FishingSession.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingSession.cs)

Rules of one angler's fishing, independent of input and scene objects.

**Constructors**

```csharp
public FishingSession(FishingSO config, Func<float> random)
```

- `config`: Tuning and fish list.
- `random`: Source of values from 0 to 1.

**Properties**

```csharp
public FishingState State { get; }
```

```csharp
public float CastCharge { get; }
```

```csharp
public float Tension { get; }
```

```csharp
public float Distance { get; }
```

Metres from the player to the bobber.

```csharp
public float StartDistance { get; }
```

How far the bobber was when the fish was hooked.

```csharp
public float Progress { get; }
```

How close the fish is to being landed, from 0 (it got away) to 1 (the bobber is at the player).

```csharp
public bool IsFishPulling { get; }
```

```csharp
public float PullAngle { get; }
```

Direction the fish pulls, in radians: 0 is right and a quarter turn is up.

```csharp
public float Stamina { get; }
```

The fish's remaining fight, from 1 down to 0.

```csharp
public bool IsTired { get; }
```

A tired fish stops pulling and can be reeled in fast.

```csharp
public FishRarity BestRarity { get; set; }
```

The rarest kind of fish the rod can take.

```csharp
public int RodLevel { get; set; }
```

The rod upgrade level, which limits some fish.

```csharp
public float RodSpeed { get; set; }
```

Shortens the wait for a bite and speeds up reeling.

**Events**

```csharp
public event Action<FishingState> StateChanged
```

```csharp
public event Action<bool> PullChanged
```

```csharp
public event Action<FishCatch> Caught
```

```csharp
public event Action<LossReason> Lost
```

**Methods**

```csharp
public void BeginCharge()
```

Starts building cast power. Only valid when idle.

```csharp
public float ReleaseCast()
```

Ends charging and returns the launch speed of the bobber.

```csharp
public void Land(WaterType water, float distance, HotspotHit hit = HotspotHit.None)
```

Reports that the bobber landed in water. A cast that lands too close to the player fails.

- `water`: The water it landed in.
- `distance`: Metres from the player to the bobber.
- `hit`: Bonuses earned where the bobber touched down, retained until the catch.

```csharp
public void Hook(float distance)
```

Strikes: hooks a biting fish, or reels in an untouched line.

- `distance`: Metres from the player to the bobber now.

```csharp
public void Cancel()
```

Returns to idle without reporting a loss.

```csharp
public void Fail(LossReason reason)
```

Ends the attempt as a loss.

```csharp
public void Tick(float deltaTime, Vector2 fight, bool reeling)
```

Advances time.

- `deltaTime`: Seconds since the last call.
- `fight`: Which way the player leans the rod, up to length one.
- `reeling`: Whether the reel is being wound.

```csharp
public void TurnAround()
```

The fish has hit the edge of where it can swim, so it pulls the other way.

## FishingState

```csharp
public enum FishingState
```

Source: [FishingState.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingState.cs)

Stage of a fishing attempt.

**Values**

```csharp
Idle
```

```csharp
Charging
```

```csharp
Casting
```

```csharp
Waiting
```

```csharp
Bite
```

```csharp
Reeling
```

## HotspotHit

```csharp
public enum HotspotHit : byte
```

Source: [FishingHotspot.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingHotspot.cs)

Rewards locked in at splashdown. A golden centre earns both bonuses.

**Values**

```csharp
None = 0
```

```csharp
Ring = 1
```

```csharp
Centre = 2
```

```csharp
Golden = 4
```

## LossReason

```csharp
public enum LossReason
```

Source: [FishingState.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/FishingState.cs)

Why a fishing attempt ended without a catch.

**Values**

```csharp
HitGround
```

```csharp
MissedBite
```

```csharp
LineSnapped
```

```csharp
TooFar
```

```csharp
TooClose
```

## PlayerFishBucket

```csharp
public class PlayerFishBucket : NetworkBehaviour
```

Source: [PlayerFishBucket.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/PlayerFishBucket.cs)

One player's fish and Fishdex. The host owns both and sends them only to that player.

**Properties**

```csharp
public int Count { get; }
```

```csharp
public int Capacity { get; }
```

```csharp
public bool IsFull { get; }
```

```csharp
public FishingSO Config { get; }
```

```csharp
public UpgradeCatalogSO UpgradeCatalog { get; }
```

**Events**

```csharp
public event Action Changed
```

Raised on the owner and the host after the contents change.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public bool TryGetDexEntry(FishSO species, out FishdexEntry entry)
```

What this player knows of a species, if they have caught it. Valid on the owner and the host.

```csharp
public void Record(FishCatch fishCatch)
```

Notes a catch in the Fishdex. Host only.

```csharp
public void SetDiscovered(FishSO species, bool discovered)
```

Adds or forgets a species in the Fishdex without a catch, for cheats. Host only.

```csharp
public FishCatch Get(int index)
```

The fish at a position in the bucket. Valid on the owner and the host.

```csharp
public FishRecord GetRecord(int index)
```

The network form of the fish at a position, to name it in a request.

```csharp
public bool TryAdd(FishCatch fishCatch)
```

Adds a catch unless the bucket is full. Host only.

```csharp
public bool TryRemove(int index, FishRecord expected, out FishCatch fishCatch)
```

Takes out the fish at a position, if it is still the expected one. Host only.

**Network calls**

```csharp
[ServerRpc]
public void Release(int index)
```

Asks the host to release the fish at a position.

```csharp
[ServerRpc]
private void Identify(string player)
```

## RodBender

```csharp
public class RodBender : MonoBehaviour
```

Source: [RodBender.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/RodBender.cs)

Moves a rod's base as if held in paws, and bends its bone chain so its tip points at a target. The bones lie along their parent's +Y, base first. Nothing runs by itself: the owner calls `Hold`, then `Aim` or `Relax`, once per frame so the rod and anything attached to its tip are updated in a known order.

**Properties**

```csharp
public Transform Tip { get; }
```

The end of the rod, where the line attaches.

**Methods**

```csharp
public void Hold(Transform view, Vector2 input, float reach, float turnDegrees, float smoothTime, float deltaTime)
```

Pulls the rod's base toward the input and turns it that way, like paws moving the handle. The turn is about the handle end. Call before `Aim`, which then bends the rod to keep pointing at its target.

- `view`: The camera, whose right and up give the meaning of the input.
- `input`: Right and up, up to length one. Zero lets the rod return to rest.
- `reach`: How far, in metres, the base moves at full input.
- `turnDegrees`: How far the rod turns at full input.
- `smoothTime`: Seconds the paws take to follow the input.
- `deltaTime`: Seconds since the last call.

```csharp
public void Aim(Vector3 target, float maxDegrees, float deltaTime)
```

Bends the rod so its tip points at a world position, as far as the limit allows.

- `target`: Where the tip should point.
- `maxDegrees`: The most the rod may bend along its whole length.
- `deltaTime`: Seconds since the last call.

```csharp
public void Relax(float deltaTime)
```

Lets the rod spring back straight.

## RodMeshBuilder

```csharp
public static class RodMeshBuilder
```

Source: [RodMeshBuilder.cs](../../Assets/CatQuarium/Scripts/Aquatics/Fishing/RodMeshBuilder.cs)

Builds a tapered rod mesh skinned to a chain of bones stacked along +Y from the origin.

**Methods**

```csharp
public static Mesh Build(int boneCount, float length, float baseRadius, float tipRadius, int sides = 8)
```

Builds the mesh. Bone i sits at (0, i * length / boneCount, 0) with no rotation, and the bind poses assume that layout under a root at the origin.

- `boneCount`: Number of bones along the rod.
- `length`: Rod length.
- `baseRadius`: Radius at the handle.
- `tipRadius`: Radius at the tip.
- `sides`: Number of sides around the rod.
