# CatQuarium.Aquatics.Tanks

[API index](README.md)

## AlgaeSheet

```csharp
public class AlgaeSheet
```

Source: [AlgaeSheet.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AlgaeSheet.cs)

The algae left on a pane of glass being scraped, as a grid of cells. It starts covering all of it evenly. Positions are in metres from the pane's bottom left corner.

**Constructors**

```csharp
public AlgaeSheet(Vector2 size)
```

**Properties**

```csharp
public int Columns { get; }
```

```csharp
public int Rows { get; }
```

```csharp
public Vector2 Size { get; }
```

```csharp
public float Left { get; }
```

How much of the algae is still on the glass, from 0 to 1.

**Methods**

```csharp
public float At(int column, int row)
```

How much is left in a cell, from 0 to 1.

```csharp
public bool Scrape(Vector2 from, Vector2 to, Vector2 blade)
```

Drags a blade of this size from one place to another. True if it took anything off.

## AquaLightChoice

```csharp
public class AquaLightChoice
```

Source: [AquascapeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapeCatalogSO.cs)

A colour for the tank's lamp.

**Fields**

```csharp
public string id
```

```csharp
public string displayName
```

```csharp
public Color colour
```

```csharp
public float intensity
```

## AquaPiece

```csharp
public struct AquaPiece
```

Source: [AquaPiece.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquaPiece.cs)

A rock or plant standing in a display tank. Its height comes from the ground under it.

**Fields**

```csharp
public int Id
```

Tells pieces apart while others come and go. Unique within its tank.

```csharp
public int Item
```

Position in the catalog's pieces.

```csharp
public int Variant
```

Which of the item's looks it has.

```csharp
public float X
```

Metres from the middle of the floor, across.

```csharp
public float Z
```

Metres from the middle of the floor, front to back.

```csharp
public Quaternion Rotation
```

```csharp
public float Size
```

**Methods**

```csharp
public static bool TryMake(AquascapeCatalogSO catalog, Vector2 floor, int count, int item, int variant, Vector2 point, Quaternion rotation, float size, out AquaPiece piece)
```

A piece as it would be placed: kept inside the glass, with its size within limits and a rotation its kind allows.

- Returns: False if there is no such item, the tank is full or a number is not a number.

```csharp
public static Vector2 Inside(Vector2 point, Vector2 floor)
```

The nearest place to a point that is inside the glass.

```csharp
public static Quaternion Allowed(AquaPieceKind kind, Quaternion rotation)
```

A rotation as a kind of piece can take it: hardscape any way up, plants only turned.

```csharp
public static bool IsRotation(Quaternion value)
```

Whether a value describes a rotation at all.

## AquaPieceChoice

```csharp
public class AquaPieceChoice
```

Source: [AquascapeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapeCatalogSO.cs)

A rock, piece of wood or plant.

**Fields**

```csharp
public string id
```

```csharp
public string displayName
```

```csharp
public AquaPieceKind kind
```

```csharp
public GameObject prefab
```

```csharp
public List<GameObject> variants
```

**Properties**

```csharp
public int VariantCount { get; }
```

**Methods**

```csharp
public GameObject Look(int variant)
```

The prefab for one of its looks; 0 is the main one.

## AquaPieceKind

```csharp
public enum AquaPieceKind
```

Source: [AquascapeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapeCatalogSO.cs)

Which tab of the decorating screen a piece is listed under.

**Values**

```csharp
Hardscape
```

```csharp
Plant
```

## Aquascape

```csharp
public class Aquascape : NetworkBehaviour
```

Source: [Aquascape.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/Aquascape.cs)

What players have built in a display tank. Shared by all of them; the host makes every change.

**Properties**

```csharp
public AquascapeCatalogSO Catalog { get; }
```

```csharp
public Transform Floor { get; }
```

```csharp
public Vector2 FloorSize { get; }
```

```csharp
public SubstrateField Field { get; }
```

```csharp
public SubstrateCover Cover { get; }
```

```csharp
public int Substrate { get; }
```

```csharp
public int Lamp { get; }
```

```csharp
public int PieceCount { get; }
```

```csharp
public bool IsEmpty { get; }
```

Whether no rock or plant is in it. The shape of the ground does not count.

**Events**

```csharp
public event Action LooksChanged
```

Raised after the substrate or lamp is changed.

```csharp
public event Action GroundChanged
```

Raised after the ground is reshaped.

```csharp
public event Action PiecesChanged
```

Raised after pieces are added, removed, moved or turned.

```csharp
public event Action CoverChanged
```

Raised after moss or grass is painted or erased.

**Methods**

```csharp
public AquaPiece GetPiece(int index)
```

```csharp
public override void OnStartServer()
```

```csharp
public void Restore(int substrate, int lamp, IReadOnlyList<byte> levels, IReadOnlyList<byte> paint)
```

Puts back a saved substrate, lamp, ground and paint. Host only.

```csharp
public bool TryAddPiece(int item, int variant, Vector2 point, Quaternion rotation, float size)
```

Adds a piece, if it is allowed. Host only.

**Network calls**

```csharp
[ServerRpc]
public void RequestSubstrate(int substrate, NetworkConnection sender = null)
```

```csharp
[ServerRpc]
public void RequestLamp(int lamp, NetworkConnection sender = null)
```

```csharp
[ServerRpc]
public void RequestSculpt(SubstrateTool tool, Vector2 point, float radius, float target, NetworkConnection sender = null)
```

Asks the host for one stroke of a brush.

```csharp
[ServerRpc]
public void RequestResetGround(NetworkConnection sender = null)
```

Asks the host to flatten the ground again.

```csharp
[ServerRpc]
public void RequestAddPiece(int item, int variant, Vector2 point, Quaternion rotation, float size, NetworkConnection sender = null)
```

```csharp
[ServerRpc]
public void RequestMovePiece(int id, Vector2 point, NetworkConnection sender = null)
```

Asks the host to slide a piece across the floor. It stays inside the glass.

```csharp
[ServerRpc]
public void RequestRotatePiece(int id, Quaternion rotation, NetworkConnection sender = null)
```

Asks the host to turn a piece. Plants stay upright whatever is asked.

```csharp
[ServerRpc]
public void RequestRemovePiece(int id, NetworkConnection sender = null)
```

```csharp
[ServerRpc]
public void RequestClear(NetworkConnection sender = null)
```

Asks the host to take every piece out.

## AquascapeCatalogSO

```csharp
public class AquascapeCatalogSO : ScriptableObject
```

Source: [AquascapeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapeCatalogSO.cs)

Everything a display tank can be decorated with, and the limits on doing so.

**Properties**

```csharp
public IReadOnlyList<SubstrateChoice> Substrates { get; }
```

```csharp
public IReadOnlyList<AquaPieceChoice> Pieces { get; }
```

```csharp
public IReadOnlyList<AquaLightChoice> Lights { get; }
```

```csharp
public int MaxPieces { get; }
```

```csharp
public float MinPieceSize { get; }
```

```csharp
public float MaxPieceSize { get; }
```

```csharp
public Color MossColour { get; }
```

```csharp
public Color GrassColour { get; }
```

```csharp
public Material OutlineMask { get; }
```

```csharp
public Material OutlineLine { get; }
```

```csharp
public Color OutlineColour { get; }
```

```csharp
public float OutlineWidth { get; }
```

```csharp
public float MinBrushRadius { get; }
```

```csharp
public float MaxBrushRadius { get; }
```

```csharp
public float StrokeSeconds { get; }
```

```csharp
public float StrokeLift { get; }
```

```csharp
public float StrokeBlend { get; }
```

**Methods**

```csharp
public SubstrateField CreateField(Vector2 floor)
```

Level ground for a tank floor of this size.

```csharp
public int IndexOfSubstrate(string id)
```

```csharp
public int IndexOfPiece(string id)
```

```csharp
public int IndexOfLight(string id)
```

## AquascapePanel

```csharp
public class AquascapePanel : InteractionPanel
```

Source: [AquascapePanel.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapePanel.cs)

The local player decorating a display tank: the camera moves up to the glass, a panel at the side offers things to put in, and the cursor sculpts and paints the ground, places pieces, drags them about and turns hardscape by its gimbal. A gamepad moves the cursor with the left stick. E or Escape leaves.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public bool TryUse(Aquascape aquascape)
```

Starts decorating a tank, unless another screen is open.

```csharp
protected override void OnClosed()
```

## AquascapeView

```csharp
public class AquascapeView : MonoBehaviour
```

Source: [AquascapeView.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapeView.cs)

Shows what is in a display tank: its ground and the paint on it, its pieces and the colour of its lamp.

**Methods**

```csharp
public bool TryPick(Ray ray, out int id)
```

The piece seen where a ray points: the nearest whose surface it meets, ignoring whatever the ground hides. Plants are thin, so where no surface is met, the box around a plant will do.

```csharp
public bool TryGetShape(int id, out Transform shape)
```

The object that shows a placed piece.

- Returns: False if it is no longer in the tank.

```csharp
public bool TryGet(int id, out AquaPiece data, out Vector3 centre, out float radius)
```

A placed piece as it is shown, with the middle it turns about and how far it reaches from there.

- Returns: False if it is no longer in the tank.

```csharp
public void Hold(AquaPiece piece)
```

Shows a piece where and how this player has it, until `LetGo`.

```csharp
public void LetGo()
```

```csharp
public static void Stand(Transform piece, Vector2 point, float ground, Quaternion rotation, float size)
```

Stands a piece on the ground, turned about the point halfway up its shape, so that tipping it over leaves it where it was.

- `piece`: A child of the tank's floor.
- `point`: Where on the floor.
- `ground`: The height of the ground there.
- `rotation`: How it is turned.
- `size`: Its scale.

## BreedingTankSO

```csharp
public class BreedingTankSO : TankSO
```

Source: [BreedingTankSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/BreedingTankSO.cs)

A tank fixed in the breeding room. Its fish are kept to breed, not sold.

**Properties**

```csharp
public override bool GoesInShelfSlot { get; }
```

```csharp
public override bool ForSale { get; }
```

## CoverKind

```csharp
public enum CoverKind
```

Source: [SubstrateCover.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/SubstrateCover.cs)

Something that can be painted onto the substrate.

**Values**

```csharp
Moss
```

```csharp
Grass
```

## CoverSurface

```csharp
public class CoverSurface : MonoBehaviour
```

Source: [CoverSurface.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/CoverSurface.cs)

Shows the moss and grass painted on a substrate: a skin just above the ground, with a texture that is clear wherever nothing is painted.

**Methods**

```csharp
public void Shape(SubstrateField field)
```

Follows the shape of the ground.

```csharp
public void Paint(SubstrateField field, SubstrateCover cover, AquascapeCatalogSO catalog)
```

Redraws what is painted.

## DisplayTankSO

```csharp
public class DisplayTankSO : TankSO
```

Source: [DisplayTankSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/DisplayTankSO.cs)

A tank on its own stand that players aquascape. Its fish are theirs to keep.

**Properties**

```csharp
public override bool GoesInShelfSlot { get; }
```

```csharp
public override bool ForSale { get; }
```

## FeedingPanel

```csharp
public class FeedingPanel : InteractionPanel
```

Source: [FeedingPanel.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/FeedingPanel.cs)

The local player feeding a tank: the camera moves to the glass and a bottle of flakes above the water follows their hand, on the mouse or the left stick. Jerking it down shakes flakes out; enough jerks and the fish are fed. E or Escape stops.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public bool TryUse(FishTank tank)
```

Starts feeding a tank, if it is waiting for food and no other screen is open.

```csharp
protected override void OnClosed()
```

## FeedingRules

```csharp
public static class FeedingRules
```

Source: [FeedingRules.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/FeedingRules.cs)

When tanks are fed. Each day has two feeding windows, the morning and the night, each numbered by a key: the morning of day d is 2d and its night is 2d+1. A window is open during its phase and closed after it.

**Methods**

```csharp
public static int OpenKey(int day, DayPhase phase)
```

The key of the window now open, or -1 in the afternoon.

```csharp
public static int ClosedBefore(int day, DayPhase phase)
```

Every window with a key below this one has closed.

```csharp
public static int Missed(int settled, int closedBefore, int fedKey)
```

How many windows closed unfed since the last settling. A tank is fed in only one window at a time.

```csharp
public static bool IsHungry(int fishCount, int day, DayPhase phase, int fedKey)
```

Whether a tank with fish in it is waiting to be fed.

## FishTank

```csharp
public class FishTank : NetworkBehaviour, IPickUpRule, IInteractable
```

Source: [FishTank.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/FishTank.cs)

A placed tank. Shared by all players; the host owns its fish.

**Properties**

```csharp
public TankSO Tank { get; }
```

```csharp
public IReadOnlyList<FishCatch> Contents { get; }
```

```csharp
public float Dirt { get; }
```

From 0 (clean) to 1.

```csharp
public FishingSO Fishing { get; }
```

Whether it is dirty enough to harm its fish and put people off.

```csharp
public bool IsDirty { get; }
```

```csharp
public TankCareSO Care { get; }
```

```csharp
public int FedKey { get; }
```

The key of the feeding window it was last fed in.

```csharp
public int Settled { get; }
```

The first feeding window not yet counted as missed.

```csharp
public bool IsHungry { get; }
```

Whether it holds fish, a feeding window is open and it has not been fed in it.

```csharp
public int FishCount { get; }
```

How many fish it holds, on any machine.

```csharp
public bool CanPickUp { get; }
```

Not while it holds fish, or anything a player has arranged in it.

```csharp
public string WaterName { get; }
```

What kind of water its fish have made it.

**Events**

```csharp
public event Action Changed
```

Raised after the fish in the tank, or its dirt, change.

```csharp
public event Action Removed
```

Raised when the tank is removed from the game.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public override void OnStopClient()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public FishRecord GetRecord(int index)
```

```csharp
public bool TryAdd(FishCatch fishCatch)
```

Adds a fish that came from nobody's bucket, unless the tank rules refuse it. Host only.

```csharp
public void RestoreDirt(float dirt)
```

Sets the dirt to a saved level. Host only.

```csharp
public void RestoreFeeding(int fedKey, int settled)
```

Sets which window it was last fed in and which it has settled up to. Host only.

**Network calls**

```csharp
[ServerRpc]
public void RequestFeed(NetworkConnection sender = null)
```

Asks the host to feed the tank.

```csharp
[ServerRpc]
public void RequestClean(NetworkConnection sender = null)
```

Asks the host to clean the tank.

```csharp
[ServerRpc]
public void RequestDeposit(int bucketIndex, FishRecord expected, NetworkConnection sender = null)
```

Asks the host to move a fish from the sender's bucket into this tank.

```csharp
[ServerRpc]
public void RequestWithdraw(int tankIndex, FishRecord expected, NetworkConnection sender = null)
```

Asks the host to move a fish from this tank into the sender's bucket.

## FlakeFloat

```csharp
public class FlakeFloat : MonoBehaviour
```

Source: [FlakeFloat.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/FlakeFloat.cs)

Makes falling flakes float: below the water's surface each one brakes, then drifts and barely sinks. Needs a particle system that simulates in the world.

**Properties**

```csharp
public float Surface { get; set; }
```

The height of the water's surface in the world. Nothing floats until it is set.

## Gimbal

```csharp
public class Gimbal : VisualElement
```

Source: [Gimbal.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/Gimbal.cs)

Rings around a thing in the world, one for each axis it can be turned on. Drawn on the screen, so nothing in the tank hides them.

**Constructors**

```csharp
public Gimbal()
```

**Methods**

```csharp
public static Vector3 Axis(int ring)
```

The axis a ring turns around: 0 for x, 1 for y, 2 for z.

```csharp
public static float Angle(Vector2 drag, Vector2 along, float degreesPerUnit)
```

How far a drag turns a ring: only movement along the ring, where it was grabbed, counts.

- `drag`: How far the pointer has moved.
- `along`: Which way the grabbed point moves on screen as the angle grows.
- `degreesPerUnit`: Degrees for each unit of movement.

```csharp
public void Show(Camera view, Vector3 centre, float radius, Quaternion frame, int held, bool spinOnly = false)
```

Puts the rings around a point in the world.

- `view`: The camera looking at it.
- `centre`: The middle of the rings.
- `radius`: Their size in metres.
- `frame`: Which way the axes point.
- `held`: The ring being dragged, -1 for none.
- `spinOnly`: Only the ring that spins it, for a thing that has to stay upright.

```csharp
public void Hide()
```

```csharp
public int Find(Vector2 point, float reach, out Vector2 along)
```

The ring under a point of the panel.

- `point`: Where the pointer is.
- `reach`: How near a ring it has to be.
- `along`: Which way the ring runs there, towards growing angles.
- Returns: The ring, or -1 if none is near enough.

## GlassCleaningPanel

```csharp
public class GlassCleaningPanel : InteractionPanel
```

Source: [GlassCleaningPanel.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/GlassCleaningPanel.cs)

The local player cleaning a tank: the camera moves up to the glass on their side and they drag a scraper across it, taking off the film of algae. Once nearly all of it is off, the tank is clean. E or Escape stops.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public bool TryUse(FishTank tank)
```

Starts cleaning a tank, unless it is already clean or another screen is open.

```csharp
protected override void OnClosed()
```

## ITankNote

```csharp
public interface ITankNote
```

Source: [ITankNote.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/ITankNote.cs)

Something on a tank that has a line to add to the tank's screen.

**Properties**

```csharp
string Note { get; }
```

## JerkMeter

```csharp
public class JerkMeter
```

Source: [FeedingRules.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/FeedingRules.cs)

Counts jerks of a shaker: downward strokes that go far enough, fast enough. A stroke ends when the hand stops or turns back up. Not network state.

**Constructors**

```csharp
public JerkMeter(float distance, float speed, int needed)
```

**Properties**

```csharp
public int Jerks { get; }
```

```csharp
public bool Done { get; }
```

```csharp
public float Progress { get; }
```

From 0 to 1.

**Methods**

```csharp
public bool Add(float movement, float seconds)
```

Adds one frame's vertical movement, up positive, in any unit as long as it is the one the distance and the speed use.

- Returns: Whether this ended a jerk.

## MeshPick

```csharp
public static class MeshPick
```

Source: [MeshPick.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/MeshPick.cs)

Where a ray meets the actual surface of a mesh, for pointing at things that have no collider. The mesh must be readable.

**Methods**

```csharp
public static bool Raycast(Mesh mesh, Transform at, Ray ray, out float distance)
```

The nearest point where a ray meets a mesh, from either side of its faces.

- `mesh`: The shape.
- `at`: Where the shape is in the world.
- `ray`: In the world.
- `distance`: Along the ray to the point met.

## SelectionOutline

```csharp
public static class SelectionOutline
```

Source: [SelectionOutline.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/SelectionOutline.cs)

A thin line around something, seen by one camera for one frame. Nothing is added to the thing outlined.

**Methods**

```csharp
public static void Draw(Transform target, AquascapeCatalogSO catalog, Camera camera)
```

Outlines every mesh under a transform as one shape. Call each frame the line should show.

## SubstrateChoice

```csharp
public class SubstrateChoice
```

Source: [AquascapeCatalogSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/AquascapeCatalogSO.cs)

A kind of ground.

**Fields**

```csharp
public string id
```

```csharp
public string displayName
```

```csharp
public Material material
```

## SubstrateCover

```csharp
public class SubstrateCover
```

Source: [SubstrateCover.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/SubstrateCover.cs)

What is painted on a display tank's substrate, on the same grid as its heights. Each point has one kind of cover or none, held as a byte, which is what is sent and saved: 0 for bare, 1 to 127 for ever thicker moss, and 128 to 255 for ever thicker grass.

**Constructors**

```csharp
public SubstrateCover(SubstrateField field)
```

**Properties**

```csharp
public int Count { get; }
```

```csharp
public byte this[int index] { get; set; }
```

```csharp
public bool IsBare { get; }
```

Whether nothing is painted anywhere.

**Methods**

```csharp
public byte[] ToArray()
```

```csharp
public bool TryLoad(IReadOnlyList<byte> cells)
```

Takes on saved paint. Ignored if it is for a grid of another size.

```csharp
public float AmountAt(Vector2 point, CoverKind kind)
```

How thickly a kind covers any point of the floor, from 0 to 1.

```csharp
public void Paint(SubstrateTool tool, Vector2 centre, float radius, float strength, List<int> changed = null)
```

One touch of a painting brush. Painting over the other kind wears it away first.

- `tool`: One of the painting tools; others do nothing.
- `centre`: The middle of the brush.
- `radius`: How far it reaches.
- `strength`: How much one touch adds or takes in the middle, from 0 to 1.
- `changed`: If given, filled with the grid points that changed.

```csharp
public static bool IsPaint(SubstrateTool tool)
```

Whether a tool paints rather than shapes.

## SubstrateField

```csharp
public class SubstrateField
```

Source: [SubstrateField.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/SubstrateField.cs)

The ground of a display tank: a grid of heights that brushes reshape. Points are in metres from the middle of the tank's floor. Heights are held as bytes, which is what is sent and saved.

**Constructors**

```csharp
public SubstrateField(Vector2 size, int columns, int rows, float minHeight, float maxHeight, float startHeight)
```

**Properties**

```csharp
public Vector2 Size { get; }
```

Width and depth of the floor.

```csharp
public int Columns { get; }
```

Grid points across.

```csharp
public int Rows { get; }
```

Grid points front to back.

```csharp
public int Count { get; }
```

```csharp
public float MaxHeight { get; }
```

```csharp
public byte this[int index] { get; set; }
```

**Methods**

```csharp
public byte[] ToArray()
```

```csharp
public bool TryLoad(IReadOnlyList<byte> levels)
```

Takes on saved heights. Ignored if they are for a grid of another size.

```csharp
public void Reset()
```

Flattens the ground to how a new tank has it.

```csharp
public Vector2 PointOf(int column, int row)
```

Where a grid point is, as (x, z).

```csharp
public float HeightOf(int column, int row)
```

```csharp
public float HeightAt(Vector2 point)
```

The height of the ground at any point; outside the floor, that of the nearest edge.

```csharp
public void Apply(SubstrateTool tool, Vector2 centre, float radius, float lift, float blend, float target, List<int> changed = null)
```

One touch of a brush, strongest in its middle and fading to nothing at its rim.

- `tool`: What the brush does.
- `centre`: The middle of the brush.
- `radius`: How far it reaches.
- `lift`: Metres that raising or lowering moves the middle.
- `blend`: Share of the way smoothing or levelling takes the middle, from 0 to 1.
- `target`: The height levelling pulls towards.
- `changed`: If given, filled with the grid points that moved.

```csharp
public bool Raycast(Ray ray, out Vector3 hit)
```

Where a ray first meets the ground, including its sides as seen through the glass.

- `ray`: In the floor's space: y up from the floor.
- `hit`: The point met.

## SubstrateMesh

```csharp
public static class SubstrateMesh
```

Source: [SubstrateMesh.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/SubstrateMesh.cs)

Turns a substrate's heights into a mesh: its surface, and the four sides seen through the glass.

**Methods**

```csharp
public static void BuildSurface(SubstrateField field, Mesh mesh, float lift)
```

Rewrites `mesh` as the top of the ground only, raised by `lift`, with one texture stretched across the whole of it.

```csharp
public static void Build(SubstrateField field, Mesh mesh)
```

Rewrites `mesh` to match the ground.

## SubstrateTool

```csharp
public enum SubstrateTool
```

Source: [SubstrateTool.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/SubstrateTool.cs)

What the brush does to a display tank's substrate: shape it, or paint on it.

**Values**

```csharp
Raise
```

```csharp
Lower
```

```csharp
Smooth
```

```csharp
Level
```

```csharp
PaintMoss
```

```csharp
PaintGrass
```

```csharp
ErasePaint
```

## TankAlgaeView

```csharp
public class TankAlgaeView : MonoBehaviour
```

Source: [TankAlgaeView.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankAlgaeView.cs)

The green film that grows over a tank's glass: even all over, and stronger the dirtier the tank. It is on both long sides, each seen only from outside. While someone here scrapes one side, that side shows what is left.

**Properties**

```csharp
public Vector3 SurfaceMiddle { get; }
```

The middle of the water's surface.

**Methods**

```csharp
public Pane Facing(Vector3 viewer)
```

The side of the glass facing a point.

```csharp
public void Scrape(Pane pane, AlgaeSheet sheet)
```

Shows only what is left of a sheet on one side, until `StopScraping`.

```csharp
public void Repaint()
```

Call after the sheet being scraped changes.

```csharp
public void StopScraping()
```

Makes the film even again.

## TankAlgaeView.Pane

```csharp
public readonly struct Pane
```

Source: [TankAlgaeView.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankAlgaeView.cs)

One side of the glass, in the world, as seen by someone facing it.

**Fields**

```csharp
public readonly Vector3 Corner
```

The bottom left corner.

```csharp
public readonly Vector3 Right
```

Along the bottom and up the side, one unit long.

```csharp
public readonly Vector3 Up
```

```csharp
public readonly Vector3 Out
```

Out of the glass, towards the viewer.

```csharp
public readonly Vector2 Size
```

**Methods**

```csharp
public Pose ViewFrom(Camera view, float fill, float headroom = 0f)
```

Where a camera must be to see the whole pane, filling this share of the screen, face on.

- `headroom`: Metres above the pane to keep in view with it.

## TankCareSO

```csharp
public class TankCareSO : ScriptableObject
```

Source: [TankCareSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankCareSO.cs)

How fast tanks get dirty and what that does to the fish. Dirt runs from 0 to 1.

**Properties**

```csharp
public float TickSeconds { get; }
```

```csharp
public float MissedFeedLoss { get; }
```

```csharp
public int ShakesToFeed { get; }
```

```csharp
public float ShakeDistance { get; }
```

```csharp
public float JerkSpeed { get; }
```

**Methods**

```csharp
public bool IsDirty(float dirt)
```

Whether a tank this dirty needs cleaning.

```csharp
public float DirtAfter(float dirt, float seconds)
```

```csharp
public float ConditionChange(float dirt, float seconds)
```

What a stretch of time at a level of dirt does to a fish's condition.

## TankFishView

```csharp
public class TankFishView : MonoBehaviour
```

Source: [TankFishView.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankFishView.cs)

Shows a tank's fish swimming: as their species' model, or as simple shapes if it has none.

## TankInventory

```csharp
public class TankInventory : Inventory<FishCatch>
```

Source: [TankInventory.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankInventory.cs)

A tank's fish, limited by the tank rules rather than by a count.

**Constructors**

```csharp
public TankInventory(TankSO tank)
```

**Methods**

```csharp
public override bool CanAdd(FishCatch fishCatch)
```

```csharp
public void ChangeCondition(float change)
```

Raises or lowers every fish's condition, announcing it once and only if any fish changed.

## TankPanel

```csharp
public class TankPanel : InteractionPanel
```

Source: [TankPanel.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankPanel.cs)

Screen for the tank you are looking at: moving fish, cleaning it, and pricing what is in it or, for a display tank, going on to decorate it.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public void Open(FishTank tank)
```

Shows a tank, unless another screen is open.

```csharp
protected override void OnClosed()
```

## TankPriceTags

```csharp
public class TankPriceTags : PriceTagGroup
```

Source: [TankPriceTags.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankPriceTags.cs)

Price tags on a tank's glass, one for each species in it.

**Methods**

```csharp
protected override void Start()
```

```csharp
protected override void OnDestroy()
```

```csharp
protected override void Refresh()
```

```csharp
public static void Describe(IReadOnlyList<FishCatch> fish, Func<ISellable, int> priceOf, int maxLines, List<string> lines)
```

Fills `lines` with a line per species. When there are more species than `maxLines`, the last line counts the ones left out.

## TankRefusal

```csharp
public enum TankRefusal
```

Source: [TankRules.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankRules.cs)

Why a fish cannot go into a tank.

**Values**

```csharp
None
```

```csharp
NoSpace
```

```csharp
WrongWater
```

## TankRules

```csharp
public static class TankRules
```

Source: [TankRules.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankRules.cs)

What may live in a tank.

**Methods**

```csharp
public static int UsedSpace(IReadOnlyList<FishCatch> contents)
```

```csharp
public static TankRefusal Check(TankSO tank, IReadOnlyList<FishCatch> contents, FishCatch fishCatch)
```

Checks a fish against a tank holding `contents`. An empty tank takes either water.

## TankSO

```csharp
public class TankSO : PlaceableSO
```

Source: [TankSO.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankSO.cs)

A tank size.

**Properties**

```csharp
public int Space { get; }
```

```csharp
public override bool GoesInShelfSlot { get; }
```

```csharp
public virtual bool ForSale { get; }
```

Whether customers can buy the fish in it.

**Methods**

```csharp
protected override void OnValidate()
```

## TankWheel

```csharp
public class TankWheel : MonoBehaviour
```

Source: [TankWheel.cs](../../Assets/CatQuarium/Scripts/Aquatics/Tanks/TankWheel.cs)

The circle on the crosshair for the tank you are looking at. Tapping the interact button opens the tank's screen; holding it brings up choices, picked by moving the mouse or left stick towards one and letting go.

**Methods**

```csharp
public void Press(FishTank tank)
```

The interact button went down on a tank.
