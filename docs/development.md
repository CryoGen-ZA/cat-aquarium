# Development

[Documentation index](README.md)

## Code
`Scripts/` holds the code and `Content/` everything else, grouped the same way: a feature's prefabs, materials and
settings are under the same path in `Content/` as its code is in `Scripts/`. Namespaces follow the path below
`Scripts/` (`Scripts/Aquatics/Tanks` is `CatQuarium.Aquatics.Tanks`).

| Folder | Contents |
| --- | --- |
| `Player/` | `FirstPersonController`, the bases for screens, with and without tabs, and the pointer a stick moves |
| `Player/Equipment/` | Hotbar, equipment pick-ups and the rod rack |
| `Player/Interaction/` | The interact button and the screens it opens, including the dialogue box |
| `Player/Menu/` | The player's own screen: inventory and store status |
| `Shop/` | The open/closed sign |
| `Shop/Building/` | Build mode, free placing on the shop floor and tank shelves |
| `Shop/Checkout/` | The register, the till and money |
| `Shop/Cleaning/` | Dirt on the floor and mopping it |
| `Shop/Computer/` | The backroom computer, its desktop and apps |
| `Shop/Staff/` | The job listing and the hired worker |
| `Shop/Customers/` | Customers, their behaviour graph and its steps |
| `Shop/Economy/` | The business's Fins, their counter, prices, and what a thing costs to run |
| `Shop/Expenses/` | Metering and paying the running costs |
| `Shop/Reputation/` | The shop's reputation and decoration bonus, and the stars that show it |
| `Shop/Stock/` | Products, crates, carrying, product shelves and ordering |
| `Shop/Upgrades/` | The upgrade catalog, who owns what, and the shop's removable walls |
| `Aquatics/Breeding/` | Breeding rules, the breeding room and its tanks |
| `Aquatics/Fishing/` | `FishingSession` (rules), `FishingController` (input and scene), `RodBender` and `RodMeshBuilder` (bending rod), HUD and fish inventory |
| `Aquatics/Tanks/` | Tank rules, networked tanks, their screen and fish visuals, and display tank aquascaping |
| `Environment/Audio/` | The music |
| `Environment/Day/` | The shared clock, its events, lighting, HUD timeline and End of Day button |
| `Environment/Sky/` | The sky config, and the renderer that drives the sky material, haze and fog |
| `Environment/Npc/` | The wandering townsfolk, the shopkeepers, the Fish Collector and their settings |
| `Environment/Vehicles/` | Bicycles: motor, wheels, lean, chase camera, the networked bike, the stand, the rider and no-riding zones |
| `Environment/World/` | `Road`, street lamps, `WaterBody`, water depth probe |
| `Core/Controls/` | Which device the player is using, and the names of its controls for prompts |
| `Core/DevCommands/` | This game's console commands and input blocking |
| `Core/DevConsole/` | The developer console, with no game code, and its tests |
| `Core/Dialogue/` | Dialogue characters, the dialogues built from graphs, and the rules for running through one |
| `Core/Events/` | `EventBus<T>` |
| `Core/Items/` | `Inventory<T>`, a generic size-limited list |
| `Core/Net/` | Co-op settings and the title menu |
| `Core/Save/` | Saving and loading |
| `Core/UI/` | Video settings, the shared scrolling list and other UI pieces |
| `Editor/Dialogue/` | The dialogue graph, its checks and its importer |
| `Editor/` | The road tool, the NavMesh and lighting bakes, and finding content by name |
| `Tests/EditMode/` | Road mesh, inventory, bucket store, fishing, tank, stock, hotbar, free placing, resting place, event bus, day, bicycle, save, money, till, price, quality, tank care, opening, wander point, upgrade, running cost, aquascaping, reputation, computer pointing, shop expansion, breeding rules, dialogue rules and graphs, and falling leaf numbering |

Layouts are the `.uxml` files in each feature's `UI/` folder under `Content/` (the HUD's is in `Content/Core/UI/`);
the shared colours and button states live in `Content/Core/UI/Palette.uss`. Edit `Game.uss` for the HUD,
`ConnectionMenu.uss` for title menus, `Computer.uss` for Cat-OS and `WorldText.uss` for signs, bubbles and
the 560 × 360 register. Keep the register Done button aligned with its collider. The developer console
keeps its own styles in `Content/Core/DevConsole/`.

Scripts find elements by name. Use `HudHint` for prompts that disappear when their text clears.
Modal panels hide sibling HUD elements during use. The day and bucket share the top left, while the
balance and reputation share the top right. Each pair wraps within its corner to leave room for
delivery text. The hotbar centres itself around the configured slot count. Each slot uses the
equipment sprite, with the equipment name as a fallback. Check screen layouts
at 1920 × 1080 and 1280 × 800, and Cat-OS on its own 1200 × 800 render texture.

Keep signs and crate labels transparent so the artwork on the prop stays visible. `DocumentLabel` applies
the configured text on enable in Edit Mode and Play Mode. `FittedLabel` scales standard text to fit the
surface when the text or layout changes. `WorldText.uss` gives the lettering the `WorldTextLit` material
(`Content/Core/UI/Shaders/`), a UI Shader Graph that applies the sun, lamps, shadows and ambient light to the text.
Speech bubbles and the register screen stay unlit on purpose so they remain readable at night.

## Title screen and video settings

`ConnectionMenu` uses the live aquarium exterior for the main, play and save pages. Settings has separate
town and reserve previews. The three views use terrain-relative positions in
`Content/Core/UI/Resources/GraphicsPresets.asset`. Menu layouts live in `Content/Core/Net/UI`.

The graphics asset also defines the five fidelity presets. The first is the initial Ultra preset. Each preset defines
a Shadows level (distance, sun map resolution and cascade count) and a Vegetation View Distance level
(detail and tree distances). Keep each group's values distinct so the menu can identify its level. Older
combinations retain their individual values and display as Custom. Model Quality adjusts LOD bias.
Clouds defaults to off for Low and Steam Deck. The global `_CQ_CloudsDisabled` skips cloud ray marching
in the menu, gameplay and sky reflections. Display controls are independent, so choosing Steam Deck
leaves the player's resolution and FPS limit intact. Start with 1280 × 800 and 30 FPS for Deck testing.
`VideoSettingsPanel` stages edits and `VideoOptions` stores applied values under `CatQuarium.Video.v1` in
PlayerPrefs. The tests in `VideoOptionsTests` parse preferences without writing to the player's profile.

`VideoRuntime` clones URP settings for the local machine and adds a global volume. It adjusts terrain detail
fades to fit the cutoff, restores the original material values on teardown and sets both FishNet frame
limits. `LocalPlayerSetup` enables colour processing for the owning camera when brightness or contrast
differs from neutral. See [the menu controls](design/controls-and-coop.md#main-menu) for joining behaviour.

## Tuning
Each feature keeps its settings in a `Config/` folder under `Content/`: `TownNpc` (how the townsfolk wander),
`PlayerMovement`, `Fishing` (cast, bite and reel values, bucket size, mutation chance and the fish list) and one asset per
species in `Content/Aquatics/Fishing/Config/Fish/`.

To add a fish, use **Create > Cat-Quarium > Fish**, give it one water type, and add it to the list in `Fishing`.

## Prompts and gamepads
Never write a key into a prompt. Write the action in braces, as in `"{Interact}: talk"`, and show it in a `PromptLabel` or
`HudHint`, which fills in the name for the device in use and changes it when the player picks up another. The names are
in `ControlNames`; a new action needs a line there. `ControlsTests` checks that the names match the bindings, and that no
two actions used at the same time share a button.

A new screen derives from `PlayerMenu`, which closes it with Escape or B and scrolls its list with the right stick. If the
player works it by pointing rather than by moving a selection, use a `StickPointer`.

## Writing dialogues
Dialogues are node graphs, made with Unity's Graph Toolkit and saved as `.dialogue` files. The townsfolk's are in
`Content/Environment/Npc/Dialogues/`.

1. **Create > Cat-Quarium > Dialogue Character** makes a speaker: name, role and **Portrait**. The portrait is a sprite
   (Texture Type *Sprite (2D and UI)*), square with a transparent background. A cat icon stands in while it is empty.
2. **Create > Cat-Quarium > Dialogue** makes a graph. Double-click it to open it, and press Space to add nodes.
3. Connect the nodes, save, and drag the file into a field that takes a dialogue, such as the one on a shop NPC's settings.

| Node | Use |
| --- | --- |
| **Start** | Where the conversation begins. One per graph. |
| **Line** | Who speaks, what they say and up to three choices. Each filled-in choice gets its own output, A, B or C. With none there is one **Next** output. |
| **Event** | Sends a named event to the character's script, then goes on. |

An output that leads nowhere ends the conversation. Mistakes are marked on their node, and are errors in the Console when
the file is saved. A graph with errors imports as an empty dialogue.

**In code**, whoever talks implements `IDialogueHost` and calls `Open` on the player's `DialoguePanel`:
- `Resolve` supplies words written in braces. The Fish Collector knows `{species}`, `{days}`, `{dueDay}` and `{multiplier}`.
- `OnDialogueEvent` acts on events. The Fish Collector knows `Accept` and `HandOver`; shopkeepers know none, and log a
  warning. Events run on the talking player's machine only, after the box has moved on or closed. Use an RPC for anything
  the host must decide.
- `CanTalk` closes the dialogue when it turns false.

## Editing items

**Cat-Quarium > Item Editor** lists everything in the game's catalogs on six tabs: buildables, products, fish,
equipment, upgrades and display tank decor.

- **Prices** can be typed straight into the list. They are whole Fins.
- Selecting an item shows all its settings, and for anything with a model, the **mesh** and **material** of each part.
  Changing one saves it into the prefab.
- **Icon** is optional. Buildables show it in the build menu, products in the computer's Stock app, and equipment in
  the hotbar. To use an image as an icon, set its Texture Type to *Sprite (2D and UI)*.
- **Duplicate** makes a new item from the selected one, with its own prefab, and adds it to the end of its catalog.
  Don't reorder or remove catalog entries: saves and co-op refer to items by their place in the list.
  Equipment and upgrades can't be duplicated, as a new one needs code to do anything.

### Fish models

A fish species can have its own 3D model, made from one picture of it.

1. Put a picture of the fish **seen from the side**, with a **transparent background** (PNG), anywhere in the project.
2. In the Item Editor's **Fish** tab, select the species and drag the picture into **Side image**.
3. Tick **Faces left** if its nose is on the left, set the **Thickness**, and press **Generate model**.

Pressing it again after a change updates the same model, saved in `Content/Aquatics/Fishing/Models/`. Tanks and the
bags customers carry use it, and species without one stay simple coloured shapes. Mutated fish are the model tinted
with the species' mutant colour. Side fins stay flat on the picture; they don't stick out.

Once it has a model, the same place sets how it catches the light: **Roughness** (0 glossy, 1 matte) and **Specular
colour** (the shine), each with an optional texture. Import a roughness map with sRGB turned off.

Each species also has a **Size** slider, with or without a model: 1 is normal and 0.5 half as long. It only changes
how the fish looks; **Tank Space** sets how much room it takes.

Tank fish cruise slowly and sprint now and then, each on its own timing. The pace, and how often and how hard they
sprint, are under **Swimming** in `Content/Aquatics/Fishing/Config/Fishing.asset`.

## Editing the world
`Content/Scenes/FishingReserve.unity` is the only record of the world's layout: move, add and delete things in the Editor as
usual. Nothing regenerates it. The prefabs, materials and terrain in `Content/` are ordinary assets, edited by hand
too.

The shops and houses are prefabs in `Content/Environment/World/Buildings`. Houses of one shape share a prefab, with
their own wall colours per instance. **Cat-Quarium > Convert Buildings To Prefabs** converts the six NPC shops
and the houses, each with a `DoorStop` delivery stop. It skips buildings already connected to prefabs.

### Building paint and signs

`Building Random Color` keeps the per-building wall colours. The **Surface finish** setting adds brushwork or
grain using the red channel of `Buildings/Finishes/BrushedPaint.png` or `Walnut.png`. Keep these imports linear.
The shader projects the finish in world metres so buildings without UVs use the same scale. Use **WoodUV**
on moving panels such as the shop's Open and Closed faces so the grain turns with them.

Adjust **Wood lightness** and **Wood variation** on `WalnutSign` for the six NPC shops, bicycle stand and
trail signs. The fish shop uses `AquariumFinish` with its own lighting adjustment. Its 8 × 8 palette positions
select paint, wood and trim in `AquariumFinish(uv)` in the shader. Keep these positions and the FBX material
remaps when re-exporting buildings. The street furniture still uses the original `MAT_Aquarium`.

### Window lighting

`StreetLamps` switches the opaque windows with the town lights. In `Buildings/Finishes`, adjust **Window glow**
and **Fraction lit at night** on `HouseWindow`, `UpperWindow` or `StoreWindow`. The building position and window
number keep the pattern consistent across clients and nights. The glow uses emission without extra lights.

Keep the FBX material remaps for these windows. On import, `WindowImporter` writes a window number and height
into UV0 on glass with the **Window** finish. Panes separated by up to 25 cm share one light, including garage
door panes. Leave transparent panes on their own material, such as the fish shop's `ShopGlass`.

### Town furniture and fountain

`Content/Environment/World/StreetFurniture/Promenade.fbx` supplies the shared meshes for the benches, lamps,
bins and fountain. The solid parts sample `Aquarium_Palette.png` through `MAT_Aquarium`. Keep the mesh names
and palette UVs when re-exporting. Move the scene roots so their colliders, lantern glass and lights stay aligned.
The dumpster in the rear recess belongs to `PFB_Aquarium` and uses `World/Meshes/ShopDumpster.asset`.
Keep its solid box collider under `DustBin` so players can empty dustpans and discard empty crates.

The three pools use `FountainWater`, a shallow version of the reserve water with map flow disabled.
`FountainCascade` uses the same foam texture and colours. On the streams, UV0.x wraps around the stream
and UV0.y increases from 0 to 1 along its path. Splash discs use a unit circle centred at (4, 2) in UV0.
Adjust **Flow speed** on `Water/Materials/FountainCascade` to change the animation.

### Town and reserve details

In FishingReserve, expand `Town and reserve details` to move props and ambient effects by location.
Duplicate a whole object to keep its distance cutoff (`LODGroup`) and any simple colliders together.
Leave the ends of both fishing platforms clear for casting. Only the larger props need solid colliders.

Most town props under `Content/Environment/World/Details/Meshes` share `HarbourPaint`. Their UVs select
colours from `HarbourPalette`. The tents, timber and camp gear use the `TrailCraft` atlas for bark,
moss, canvas and fabric. Stone clusters share the MegaKit rock material. Keep the oyster mushrooms
in the nearest LOD on each log and the path through each tent's separate wall colliders open.

The meshes under `Details/Effects` share the `HarbourMotes` material
and sprite sheet. Each particle stores its centre in the vertex positions, corner in UV0, motion
parameters in UV1, dimensions and travel and fade distances in UV2, and tint in vertex colour.
`Breeze` also stores each leaf's number (from zero) in the third component of UV0. It needs as many leaves as the
material's **Leaf Density** slider allows.
Keep the mesh bounds large enough to contain the full motion, since the vertex shader moves the quads.
If moving park trees, move their `Breeze` objects with them. Centre each over the visible canopy
in X and Z, about four metres above the tree base. Street markers called `Tree` can have no renderer.

`DayLighting.Apply` supplies day progress and darkness in `_CQAmbientTime.xy` for haze, pollen and insects.
Keep the `Fireflies and lamp moths` group inactive in the saved scene. The existing `StreetLamps`
night effects list enables it alongside the beacon.

### Beacon pier

`Reserve/BeaconPier` in FishingReserve uses the prefab in `Content/Environment/World/Reserve/BeaconPier`.
The pivot is at the centre of the round landing. The boardwalk runs inland along local +Z to the beach
trail at world Z 122. Its first 12 m slope up to a deck 2.65 m above the ocean collider. Keep the deck
colliders on Default so the player's water depth check counts the boards as dry ground. The beach
crossing runs under the deck near Z 96. The `RopeRail` mesh connects 53 posts in one continuous run
from the beach around the landing and back, leaving both entrances clear. The ropes continue above
the low wooden rails at the fishing bays.

The scene's `StreetLamps` component switches the five pier lamps, the lens and the lighthouse's
`Beacon` group at night. The group starts inactive. Its looping `BeaconSweep` animation turns the
spotlight and the translucent beam together once every 12 seconds. Both follow the same tilted axis.
Use **Wood variation** on `OiledPlanks` and **Paint variation** on `CoralLimewash` to adjust the finish.

### Editing the aquarium

`Town/Fish Shop` is an instance of `PFB_Aquarium.prefab`. Its `Model/Aquarium` child is one linked FBX.
To update the artwork, export the whole building with all upgrade parts visible to
`Content/Environment/World/Buildings/Aquarium/Aquarium.fbx`. Keep the existing `.meta` file, building origin,
dimensions and material names (`Aquarium_Painted` and `ShopGlass`). Unity updates the existing model in place.
Leave the model linked and keep its meshes together.

`UpgradeGate` matches each **Model Part** to an object or group anywhere under `Model`. Each name should be unique.
You can reorder or regroup objects. If you rename a part, update the matching field on the prefab.

| Upgrade | Objects hidden when purchased |
| --- | --- |
| Store expansion 1 | `Store_1_Partition`, `Store_1_Shutters` |
| Store expansion 2 | `Store_2_Partition`, `Store_2_Shutters` |
| Store expansion 3 | `Store_3_Partition`, `Store_3_Shutters` |
| Breeding room 1 | `Breeding_1_Door` |
| Breeding room 2 | `Breeding_2_Partition` |

`BuildArea` automatically reserves the bounds of each window renderer named `Pane_*` under `Model`.
Unity owns the colliders, navigation obstacles, lights, labels and tank positions. If you move a wall or opening,
adjust its gameplay objects in the prefab too. Keep the tank list in save-game order. The scene supplies the
day clock, the terminal's FishNet scene ID and the separate rotating open/closed sign.

### Layout changes

After changing the layout:
- **Cat-Quarium > Bake NavMesh** after moving anything people walk on or around. It bakes the whole shop as open and
  saves the scene. The area covered is set on the `TownNavMesh` object, which is also the middle of where townsfolk
  wander.
- **Cat-Quarium > Bake Lighting** (see Lighting).

Things that are linked by list, not found by themselves:
- A new street lamp's light and bulb go in the lists on the `StreetLamps` component.
- Player start points are in the `PlayerSpawner` on `NetworkManager`; the player limit is on its `Tugboat`.

## The nature reserve
The reserve's ground, water and plants are in the scene and in assets under `Content/Environment/World`; nothing
regenerates them. They were first made by one-off scripts (`AgentScripts/Reserve/`, run through `unity command script
run`): `ReserveBuilder` sculpts the terrain (ridge, dam, river, beach), paints it, builds the water meshes and scatters
the plants, and `Props` places the signpost and the footbridge. Re-running them replaces what you painted by hand, so
treat them as a record of how it was made. The `Heights` stage starts from a snapshot of the original terrain, and
leaves the city rectangle (x 400-600, z 130-330) alone.

**Ground.** The eight layers live in `Content/Environment/World/Terrain`. Use Grass and Path in town, and Meadow
and Trail for the reserve lawn and dirt tracks. The other layers are Sand, Rock, ForestFloor and Cliff.
The four grass and dirt layers use 1024 × 1024 colour and normal maps in `Terrain/Textures` with matte finishes.
Grass repeats every 3.6 m, Path every 3.5 m, Meadow every 3.8 m and Trail every 3.25 m. Meadow pairs
`MeadowGrass_D` with `Meadow_N`. The distant mountains still use `Meadow_D`. The original `ReserveBuilder.Textures`
step overwrites the reserve texture maps, so use the Terrain tools' brush to paint trails.

**Plants.** The terrain's tree and detail palettes hold the MegaKit plants as prefabs in `Content/Environment/World/Reserve/Prefabs`
(`RT_` trees, bushes and rocks, `RD_` details). Their colliders are on the prefab root, because terrain trees ignore
child colliders, and the terrain must have **Enable Tree Colliders** on. Their materials have GPU instancing switched
on. Nineteen tree prefabs use explicit LOD groups. Other MegaKit FBXs request Mesh LOD generation on import. Adjust tree and detail distance in
**Terrain Settings**. Keep colliders off the waterline: a fishing cast stops at the first solid thing.

`ReserveBuilder.TownVegetation` filled the gap between the original reserve planting and the town. It reads the
road splines, house bounds and town NavMesh volume in the open FishingReserve scene. It adds to the current terrain
and keeps new trunks outside the navigation volume. Use `--args '[false]'` to preview counts or `--args '[true]'`
to save additions to `ReserveTerrain.asset`. If a road moves, clear its new route with the Terrain tools first.

Both common grass heights share `Stylized Nature MegaKit/Materials/Grass.mat`. Tune the root, tip and wind colours
together, since the wind tint can cover most of a sunlit patch. `Leaves.mat` tints the low plants. Flowers add
emission on top of the lit colour, so keep `Emissive Intensity` low. Tree species have separate leaf materials.

**Water.** The shader is `Content/Environment/World/Water/Shaders/CatQuariumWater.shader`, used by the materials in
`Water/Materials`. `Depth band strength` blends a smooth depth gradient with soft bands. `Ripple highlights`
controls the moving pale streaks independently of the sun glint. The streaks use the green noise channel of
`WaterFoam.png`. Running `ReserveBuilder.WaterMaterials` resets the three palettes and surface settings.
`WaterQuality` turns the global keyword `_CQ_WATER_SIMPLE` on when the active render pipeline asset has no depth
or opaque texture. This keeps the moving highlights and uses a fixed depth without sampling the riverbed.

At the river mouth, `Water_Ocean` draws first (queue 2999) and `Water_River` fades in over it (3000).
Both materials share `_Mouth` (world XYZ at sea level and half width along X) and `_Upstream` (XZ displacement
in metres). The shader calms the surf and softens the view of the submerged sandbar within this channel.
If the outlet moves, update both materials and `ReserveBuilder.MakeWaterMaterial`. Place the start of the
blend just upstream of every exposed step of the river mesh. A zero half width disables the blend.

The flow map is `Water/ReserveFlowMap.png`: red and green hold the flow direction times speed (0.5 is still), blue holds
painted foam. Two tools edit it (both under **Cat-Quarium > Water**):
- **Bake Flow Map From Splines** lays the map out from the `WaterFlowSpline` splines under `Water/FlowSplines` (the
  river's centreline and the reservoir's drift toward the spillway): direction follows the spline, speed follows the
  slope, foam grows where the water drops steeply. Move a knot, or change a spline's width or speed, and bake again.
- **Flow Map Painter** paints by hand in the Scene view: **Direction** brush (drag the way the water should go),
  **Speed**, **Foam** add and remove, **Smooth** and **Clear**. It saves the image as you paint and the materials follow.
  Baking again replaces the painting, so paint last.

The sea's swell is baked into the ocean's visual mesh (`Meshes/OceanVisualMesh`, a child of `Water/Ocean`), which holds
the bed depth for each vertex; the flat `Ocean` collider is what the game uses. `_WaveOmega` in the ocean material and
`WaveOmega` in `ReserveBuilder` must match. After reshaping the beach, rebuild this mesh (`WaterMeshes`).

**Checks.** `ReserveWalkabilityTests` search a grid made from the saved terrain, water meshes and tree colliders
(`Editor/Water/ReserveWalkability.cs`) under the cat's walking rules, and fail if the dam crest, either river bank, the
reservoir shore or the beach cannot be walked end to end, or if the river runs uphill. Run them after reshaping the
terrain or planting. Save the scene first, or the Test Runner stops to ask. Bake the NavMesh and Lighting again only if
the town changed: the reserve is not in the baked lighting.

## Roads and paths
The town roads use `Asphalt` and `Pavement` in `Content/Environment/World/Materials`. Their UVs are in metres.
`ConcreteSlabs` repeats every 3 m, giving four 75 cm slabs across a standard sidewalk. `YardConcrete` keeps the
large concrete pads plain. The park square and both paths share `FountainTerracotta` and use the same UV origin
at the fountain centre so the herringbone pattern lines up. The brick texture repeats every 2.5 m.

The road editor generates `RoadParts/KerbTrim` along the road-facing edge of each sidewalk. Its cream
`Trim` material wraps over the bevel and down the face of the kerb. The blocks follow the spline and stop
at intersections. They are decorative and the pavement mesh handles collisions.

**GameObject > Cat-Quarium > Road** (or **Path**) adds a short one where the Scene view is looking. Select it, press
**Edit spline** and drag or add knots with Unity's spline tools; the meshes follow.

| Setting (`Road` component) | Effect |
| --- | --- |
| Width, Pavement Width | Of the carriageway and of each pavement (0 for none) |
| Centre Line | The dashed line |
| Crossings | Metres along the first spline to each crossing's middle |
| Follow Terrain | Lie on the ground; off, use the knots' heights |

Where roads cross, their pavements and centre lines are cut away. Townsfolk keep off roads except at crossings, once
the NavMesh is baked. Paths are plain strips. Press **Rebuild all roads** after reshaping the terrain under one, or
deleting a road that crossed another.

The streets the town started with, and the dirt path through the reserve (painted on the terrain), are not splines:
they are not cut where new roads cross them. On slopes seen from far away, the terrain's simplified shape can show
through a road; lowering the terrain's **Pixel Error** reduces it.

## Lighting

Sun, moon and lamps light and shadow the scene live. The light bouncing off surfaces is baked into Adaptive Probe
Volumes, once each for morning, midday, evening and night (`Day/LightingScenarios`), and the game blends between them
as the clock runs. Sky occlusion lets ambient light follow the clock too.

**Surface Cache GI is currently on** for PC and works the bounce light out live, so the baked probes are not used. To go
back to them, untick **Surface Cache Global Illumination** on `Assets/Settings/PC_Renderer`.

**Bake after changing the layout**, and after changing sun, moon or lamp settings: **Cat-Quarium > Bake Lighting** (about
7 minutes). Without a fresh bake the bounce light belongs to the previous layout. The bake uses the compute GPU baker,
which needs no OpenCL. The first bake of a new baking set logs "Scenario has not been baked" once for each time of day.

Cloudy patches on indoor walls mean too few bake samples (`lightProbeSampleCountMultiplier` in
`Editor/LightingSetup`); finer probes only make the patches smaller. A pale strip where walls meet the ceiling is
light from above the roof, held back by the **View Bias** of the Adaptive Probe Volumes Options in
`Assets/Settings/DefaultVolumeProfile`. Its sampling noise is off, as it showed as speckle.

Walls, ground and street furniture bounce light (`Editor/LightingSetup`). Furniture you place, characters and
bicycles are lit by the probes but do not change them. Only the PC quality level uses probes.

Walls that an upgrade removes (`UpgradeGate`) do not bounce or block light in the bake, which treats the whole shop as
open. A wall still closing off a room may therefore show a little of that room's light.

### Sky and clouds
The skybox is the `CatQuarium/Sky` shader (`Content/Environment/Sky/Shaders/`, material `Sky`). It works out the air's
scattering for every pixel, so sunrise, sunset and the glow after it come from the sun's height alone, and marches one layer
of 3D-noise clouds, lit by the sun or the moon. Clouds are drawn only where sky shows, so they cost nothing behind
buildings and are not limited by the camera's far plane. `DayLighting` makes a copy of the scene's skybox material in
`Awake` and hands it to `SkyRenderer` (`Environment/Sky/`), which each frame sets the sun and moon direction, the clouds'
drift and style and the haze, and turns on the scene's exponential-squared fog in the haze's colour so the far sea meets the
horizon. Unity's default reflection does not follow a changing sky: `DynamicGI.UpdateEnvironment` leaves it alone, and a
realtime reflection probe never got drawn under this project's URP setup. So `SkyRenderer` photographs the sky into a small
cubemap (`reflectionSize` in `SkySO`, halved on Mobile) with a hidden camera whenever the day has moved on a little, and sets
that as the scene's default reflection. The water samples it, so it mirrors the sunset. `DayLighting` gives the sun's
direction even once the light is switched off, because the sky is lit for a while after sunset.

Everything tunable is in `Content/Environment/Sky/Config/Sky` (`SkySO`). The haze gradient is by day progress, like the sun's
colour, so retime the day and it needs retiming too. `Cloud Style` in that asset sets the style at start; the console command
`Cloud Style` changes it while playing, and the shader keyword `_CQ_CLOUDS_STYLIZED` is what it switches. There are two
step budgets, **High** and **Low**; Low is used on the Mobile quality level, picked the same way as the water's simple mode
(`PipelineCapabilities`). The clouds use two tiling 3D noise textures in `Content/Environment/Sky/Textures/`. **Cat-Quarium >
Generate Cloud Noise** rebuilds them identically; run it only if the generator changes.

The scene's skybox must be the `Sky` material (`SkyRenderer` logs an error otherwise). In the Editor outside Play the sky
shows the material's own defaults, not the time of day. The moon is a mesh at 700 m, so clouds always pass behind it.

Keep **Light Layers** off in the pipeline assets: with it on, point and spot lights gave no direct light in this
project. Materials are matte (smoothness 0, with specular highlights and environment reflections off); only the water is shiny.

## Events and music from code

### Event bus
`EventBus<T>` (in `Events/`) is a global channel per payload struct. It is local to each machine: the clock publishes
on all of them, so a reaction only the host may carry out must check for the server.

```csharp
private void OnEnable() => EventBus<DayEventReached>.Subscribe(OnDayEvent);
private void OnDisable() => EventBus<DayEventReached>.Unsubscribe(OnDayEvent);
EventBus<MyEvent>.Publish(new MyEvent());
```

The clock publishes `DayPhaseChanged` and `DayEventReached`. Someone joining mid-day hears the current part only.

### Music

To play music from code, pass a `MusicSO` (Create > Cat-Quarium > Music) to `CatQuarium.Audio.Music`:

```csharp
Music.Play(track); // crossfades from any other; does nothing if this one is already playing
Music.Stop();      // fades out
```

The asset holds the clip, volume, pitch, looping and fade length. Volume and pitch edits are heard at once. The game
loop's is `Content/Environment/Audio/Config/GameLoop`.

## Developer console
Press `` ` `` in the Editor or a development build; release builds have none. `Help` lists the commands, Tab completes
them and Esc closes. While it is open the cat ignores input.

`Time Scale [scale]` (host only) speeds up or slows down the game, from 0 to 20; `Time Scale 1` is normal. It drives
the day clock for everyone, but other players' movement stays at normal speed. It resets when the host stops.

`FPS [on|off]` shows a counter in the top right corner with the current frame rate (over the last half second), the
average and the 1% low over the last 1,000 frames; with no argument it toggles. It is off at the start of every session.

Adding commands is described in `Content/Core/DevConsole/README.md`; this game's own are in `Scripts/Core/DevCommands/`.

## Tests
Test Runner window (EditMode), or with the Editor open: `unity command test run --mode editor`.

## Releases
`.github/workflows/release-win-linux.yml` builds the `release` branch for win-x86, win-x64 and linux-x64 with
game-ci, then publishes a GitHub Release with the three archives attached. It only runs when started by hand: use
Actions > Build Release (Windows & Linux) > Run workflow, or `gh workflow run release-win-linux.yml -f version=v0.1.0`.
Leave `version` blank to get the tag `release-<run>-<sha>`.

- To update what gets built, merge or fast-forward `main` into `release` and push it.
- Set the repo secrets `UNITY_EMAIL`, `UNITY_PASSWORD` and `UNITY_LICENSE` (see the game-ci activation docs).
- The workflow pins `unityci/editor:ubuntu-<version>-<module>-4` images through `EDITOR_VERSION` at the top of the
  file. When you upgrade Unity, update `EDITOR_VERSION` to match `ProjectSettings/ProjectVersion.txt`, and check the
  tags exist at hub.docker.com/r/unityci/editor.
