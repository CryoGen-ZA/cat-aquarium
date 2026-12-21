# The world

[Documentation index](../README.md)

## The town
A grid of streets with pavements and crossings, shops, apartment blocks, houses, a park with a fountain, street trees,
benches and parked cars. Every shop with a sign can be entered: the Fish Shop, Hardware, Cafe, Books, Florist, Toys and the Pawn Shop (see [Shop interiors](#shop-interiors)). Street lamps light at night. The cars do not move.

**Cat-Quarium > Rebuild Town** in `Editor/TownBuilder.cs` builds ProBuilder `Kit` meshes for the original
houses and street furniture. Bake the lighting and the NavMesh again after changing the town layout.

The Fish Shop is the [aquarium prefab](../development.md#editing-the-aquarium). Its 12 × 14 m main building has
a 6 × 10 m east wing and a 9 × 14 m west wing. The west wing contains two shop bays and a two-stage breeding room.
Each store expansion removes a partition with its mouldings, uncovers a window, takes down its To Let sign and
lights the newly usable floor. Breeding upgrades remove the backroom door and then the nursery partition.
The five windows use clear `ShopGlass` and stay reserved for light and visibility when placing wall decorations.

## The nature reserve
The reserve surrounds the town on a 600 m terrain of meadow, forest, a mountain ridge, a reservoir behind a dam,
a river and the sea. Grass, wildflowers and low shrubs meet the lawns at the edge of town. Mixed groves flank the
north road and the gate trail, with a more open meadow on the slope to the beach.

**The way in.** Three trails leave the gate (a signpost at the fork names them): the **Mountain Pass** switchbacks up the
east face of the ridge, crosses the saddle (a good lookout) and drops to the dam; the **River Trail** and the **Coast
Trail** cross the meadows to the river and to the beach. Together they make a loop: gate, pass, dam, river, beach, gate.
The trails are painted on the ground and graded to climb gently. They are only a convenience: the cat can walk anywhere
under its usual rules (a slope of up to 45 degrees, water up to 0.8 m deep), and trees and rocks are solid.

**Water.** The reservoir is the **Lake**, the river is the **River** and the sea is the **Ocean**, so every fish list and
rule that applied to them still does. The dam is an earth and rock embankment with a gravel crest to walk along and a
stone spillway at its west end; the water spills down the chute and becomes the river, which meanders down to the
sea in shallow riffles and two deep pools. A ford and a plank footbridge cross it at the middle (the water there is
0.3 m deep), and a shallow bar across the river mouth joins the two halves of the beach.

All three waters use the `CatQuarium/Water` shader. Its colour deepens with the depth of the water over the ground,
the sky and sun reflect in it, and it refracts what lies beneath. The river and the reservoir drift along a **flow map**
(`Content/Environment/World/Water/ReserveFlowMap.png`) that covers the whole terrain, so the water flows without a seam
from the dam through the river and out to sea, and foams where it falls. The sea has a swell that steepens as the
bed rises, breaks into foam in the surf and runs up the sand. On a device that cannot give the shader the depth or
colour of the scene (the Mobile quality level) it falls back to a plain tint.

**Plants.** Forest on the flanks, flowers and tall grass in the meadows, birch and cherry blossom by the water,
twisted and dead trees and boulders near the saddle, dune grass and pebbles on the beach, riprap on the dam. They are
terrain trees and details from the Stylized Nature MegaKit, so they can be painted with the Terrain tools.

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
Books, Petal at the Florist, Bobbin at the Toys, Slick Nick at the Pawn Shop). Press **E** to talk to them: they greet you and
answer what you ask (`ShopNpc`, settings in `Content/Environment/Npc/Config/Shops/`, [dialogues](../development.md#writing-dialogues) in
`Content/Environment/Npc/Dialogues/`). Shopkeepers stand still, keep no state and need no network object.

Each interior sits inside the old block, so the footprints are unchanged. Walls, the doorway and the furniture have their
own colliders (under `Interior/InteriorColliders`); the interior is marked not walkable for the NavMesh, so townsfolk and
customers never go in, and a `NoRidingZone` covers the room and its doorstep. The Fish Shop uses its own modular interior.

Made by **Cat-Quarium > Build Shop Interiors** (`Scripts/Editor/TownInteriors.cs`), once per building: it removes the core and
the door leaf from the building's `Kit` mesh, adds an `Interior` object and an `InteriorKit` mesh, and skips a building that
already has an `Interior`. To redo one, delete its `Interior` and `InteriorKit` objects first. Re-run **Bake NavMesh** after.
Rebuild Town (`TownBuilder`) makes the blocks again from scratch and so undoes this; run it before, never after. Interiors are lit by a
realtime-and-baked-mixed point light each; no light probes are baked for them.

## Day and night
A day runs morning, afternoon, night. Night darkens over its set length, then holds until someone presses **End of
Day** on the backroom computer's taskbar, which pays the [running costs](economy.md#running-costs) and starts the next morning for
everyone. The host runs the clock.

The day opens at sunrise, and the sun sets over the sea in the south-west. As it reaches the horizon the moon rises opposite
it, giving a faint blue light with shadows, and stays up until the day is ended. Its colour, strength, height and direction
are in `Content/Environment/Day/Config/Day`.

### Sky and clouds
The sky follows the sun: blue by day, orange and pink at sunrise and sunset, and a purple afterglow once the sun has gone down,
before it fades to night. Clouds drift across it, lit by the sun (so their undersides glow at dusk) and by the moon at night.
A soft haze on the horizon takes the sky's colour, so the sea fades into the sunset instead of ending in a line.

The clouds come in two styles: **Realistic** (soft, billowy cumulus with a bright rim toward the sun) and **Stylized**
(chunky, with flat bands of light). The style, how cloudy it is, how high and thick the clouds are, the wind, the haze and
how the sky is coloured are in `Content/Environment/Sky/Config/Sky`. The developer console command `Cloud Style Realistic` or
`Cloud Style Stylized` switches the style on this machine, and the host can use `Time Of Day <0-1>` to jump to a point in
the day (0 is sunrise, about 0.8 is sunset) to look at the sky.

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
