# The world

[Documentation index](../README.md)

## The town
A grid of streets with pavements and crossings, shops, apartment blocks, houses, a park with a fountain, street trees,
benches and parked cars. Every shop with a sign can be entered: the Fish Shop, Hardware, Cafe, Books, Florist, Toys and the Pawn Shop (see [Shop interiors](#shop-interiors)). Street lamps light at night. The cars do not move.

The buildings, lamps, benches, bins and trees are ProBuilder meshes (one combined `Kit` mesh per object), built by
`Editor/TownBuilder.cs` from the footprints, openings and awnings the plain-box versions had. **Cat-Quarium > Rebuild
Town** rebuilds any that have no `Kit` yet. The Fish Shop got a new facade (frame, plinth, cornice, awnings) and an `InteriorKit` mesh (floorboards, skirting,
dado and crown mouldings, ceiling beams, pendant fittings, bay markings, desk, rod and crate rack detail); its walls,
colliders, wings and fittings are the originals, so the upgrade gates are untouched. Every room face has its own
skirting, dado and crown: the walls an upgrade removes carry theirs in a `Dressing` child, so it goes with them. The
shop's windows are real openings with clear glass (`Content/Environment/World/Materials/ShopGlass`); other buildings keep the opaque tinted Glass. Bake the lighting and the NavMesh again after changing the town.

## Townsfolk
Grey cats wander the town: they walk to a spot, pause and pick another. They never go into the Fish Shop, which only
customers do (its floor is the `Shop` NavMesh area). They walk around buildings, and steer around players and each
other. They have no colliders, so they never block players, and they pass through bicycles and dropped things.
The host moves them; nothing is saved. They prefer pavements and crossings to walking along the road.

Their speed, pauses and range are in `Content/Environment/Npc/Config/TownNpc`; each one is an object under `Townsfolk` in the scene. Paths
use a NavMesh (AI Navigation package): run **Cat-Quarium > Bake NavMesh** after moving anything.
The walker's size is the agent type in **Window > AI > Navigation**.

A **Fish Collector** (a cat in a tall hat) visits the shop now and then like a customer and asks for a fish that only the starter rod can catch; accept
and they come back on the deadline day to pay a large reward; see [fishing](fishing.md#rod-limited-fish-and-the-collector).

## Shop interiors

Each of the six other shops is a room you can walk into through its front door (1.3 m wide). Inside are a floor, a ceiling at
4.5 m, shelves down both sides, a counter and one **shopkeeper** (Gruff Gus at the Hardware, Latte Lou at the Cafe, Page at the
Books, Petal at the Florist, Bobbin at the Toys, Slick Nick at the Pawn Shop). Press **E** to talk to them: they say their lines
in turn (`ShopNpc`, lines in `Content/Environment/Npc/Config/Shops/`). Shopkeepers stand still, keep no state and need no network object.

Each interior sits inside the old block, so the footprints are unchanged. Walls, the doorway and the furniture have their
own colliders (under `Interior/InteriorColliders`); the interior is marked not walkable for the NavMesh, so townsfolk and
customers never go in, and a `NoRidingZone` covers the room and its doorstep. The Fish Shop is separate and hand-built.

Made by **Cat-Quarium > Build Shop Interiors** (`Scripts/Editor/TownInteriors.cs`), once per building: it removes the core and
the door leaf from the building's `Kit` mesh, adds an `Interior` object and an `InteriorKit` mesh, and skips a building that
already has an `Interior`. To redo one, delete its `Interior` and `InteriorKit` objects first. Re-run **Bake NavMesh** after.
Rebuild Town (`TownBuilder`) makes the blocks again from scratch and so undoes this; run it before, never after. Interiors are lit by a
realtime-and-baked-mixed point light each; no light probes are baked for them.

## Day and night
A day runs morning, afternoon, night. Night darkens over its set length, then holds until someone presses **End of
Day** on the backroom computer's taskbar, which pays the [running costs](economy.md#running-costs) and starts the next morning for
everyone. The host runs the clock.

As the sun reaches the horizon the moon rises opposite it, giving a faint blue light with shadows, and stays up until the
day is ended. Its colour, strength, height, direction and the night sky's brightness are in `Content/Environment/Day/Config/Day`.

The bar at the top of the screen shows the day: each part as wide as it is long, a marker for the time now and the day
number.

Lengths, timed events, lighting and the sunrise, sun and moon icons are in `Content/Environment/Day/Config/Day`. To put your own icon on the
bar, give a timed event an **Icon** (any sprite); it sits under the bar at that time. A timed event has a name, a part of the day and how far through
it (0 to 1). Night events not yet reached when the day is ended are skipped.

## Bicycles
The stand behind the Fish Shop's east wing holds one for each player in the game: one appears as each joins, and an empty one goes
when someone leaves. Look at the stand and press **E** to recall every bicycle nobody is on.

Look at a bicycle and press **E** to ride it, and **E** again to get off. The
first cat on drives; a second can ride on the back and look around with the mouse. The camera follows from behind.
Riding keeps your paws busy.

The driving is Delivery Mayhem's motorbike simulation (a copy, tuned to bicycle speeds): sprung raycast wheels, a front
wheel that turns less the faster you go, and a visual lean into corners. Pedalling uphill cancels most of the slope's
pull, and a stopped, braked bicycle stays put on a hill. The driver's machine simulates the bicycle, and
the host does while nobody drives, holding a parking brake. It cannot be ridden into the Fish Shop (any building with a
`NoRidingZone`, which every building you can enter needs) or into more than shallow water. Tune it in
`Content/Environment/Vehicles/Config/Bicycle`.

## Music

`Content/Environment/Audio/Music/GameLoopMusic.wav` plays while you are in the world: it fades in when you host or join and fades
out when you leave. Each player hears their own.
