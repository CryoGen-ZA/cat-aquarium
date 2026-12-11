# Fishing reserve

A nature reserve with an ocean, a river and a lake, a town next to it, a first-person controller and a fishing
minigame, playable in co-op over FishNet.

Open `Content/Scenes/FishingReserve.unity`, press Play and click **Host**. You start on Main Street facing the Fish Shop; walk
west to the end of the street and follow the dirt path through the reserve gate to reach the lake.

## The town
A grid of streets with pavements and crossings, shops, apartment blocks, houses, a park with a fountain, street trees,
benches and parked cars. Only the Fish Shop can be entered. Street lamps light at night. The cars do not move.

The buildings, lamps, benches, bins and trees are ProBuilder meshes (one combined `Kit` mesh per object), built by
`Editor/TownBuilder.cs` from the footprints, openings and awnings the plain-box versions had. **Cat-Quarium > Rebuild
Town** rebuilds any that have no `Kit` yet. The Fish Shop got a new facade (frame, plinth, cornice, awnings) and an `InteriorKit` mesh (floorboards, skirting,
dado and crown mouldings, ceiling beams, pendant fittings, bay markings, desk, rod and crate rack detail); its walls,
colliders, wings and fittings are the originals, so the upgrade gates are untouched. Every room face has its own
skirting, dado and crown: the walls an upgrade removes carry theirs in a `Dressing` child, so it goes with them. The
shop's windows are real openings with clear glass (`Content/Environment/World/Materials/ShopGlass`); other buildings keep the opaque tinted Glass. Bake the lighting and the NavMesh again after changing the town.

## Co-op
One player hosts. Others type the host's IP address and click **Join** (default port 7770, UDP; over the internet the
host must forward it). Settings are in `Content/Core/Net/Config/Coop`. Up to 4 players (see Editing the world). Closing the game leaves the session, and if the
host leaves everyone is returned to the menu.

| Thing | Decided by |
| --- | --- |
| Movement and look | Each player's machine (`NetworkTransform`) |
| Casting, bobber, bites, reeling, catches | Host (`FishingController` runs `FishingSession`) |
| Fish buckets | Host (`FishBucketStore`); only the owner receives their contents |
| Upgrades | Host (`BusinessUpgrades` for the shop, `PlayerUpgrades` for each cat) |
| Who is on the computer | Host (`ComputerTerminal`), one player at a time |
| Who is at a till, and what is in its drawer | Host (`Till`), one cashier at a time. Change laid out is only seen by the cashier |

Everything stays in one scene, so players can be anywhere in it at once. The player is `Content/Player/Prefabs/Player.prefab`;
`LocalPlayerSetup` turns on input, camera and HUD only for your own cat.

To test two players on one computer, use **Window > Multiplayer > Multiplayer Play Mode**: host in the main Editor and
join with `localhost` from a virtual player.

## Controls
| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move / look | WASD / mouse | Left / right stick |
| Sprint / jump | Shift / Space | Left stick press / A |
| Cast, strike, reel | Left click | X |
| Open / close your [menu](#player-menu) | Tab | Select |
| In your menu or the build menu: change tab | Click the tab | D-pad left, right |
| At a tank: open its screen / choose from its wheel | Tap E / hold E, move the mouse, let go | Tap / hold Y, right stick |
| Use the computer, pick up a rod, pick up or put down a crate | E | Y |
| At a till: pick up money, give change, press Done / leave | Left click / E or Escape | Left stick moves the pointer, south button / Y |
| Choose a hotbar slot | 1-9, mouse wheel | D-pad left, right |
| Drop the selected item | G | D-pad down |
| Carrying a crate: stock the aimed shelf spot / take back (hold) | Left / right click | Right / left trigger |
| Build menu (inside the Fish Shop) | B | Left shoulder |
| Rotate | R | Right shoulder |
| Place / cancel placing | Left / right click | Right / left trigger |
| Pick up a placed item | X | Right stick press |
| Get on / off a bicycle | E | North button |
| Driving a bicycle: pedal and reverse, steer / brake / pedal hard | W, S, A, D / Space / Shift | Left stick / south button / left stick press |
| Free the cursor | Escape (click to capture again) | |

Hold to charge a cast and release to throw. The bobber has to land at least 12 m from you, so a weak cast fails with
"Cast farther out." Click when the bobber dips to hook the fish, then fight it.

- One bar shows the tension of the line, from green to red. Full tension snaps the line.
- The fish pulls from the moment it is hooked. A red arrow shows which way, and the bobber swims off that way. The
  bobber stays where the fish dragged it, creeps on a little between pulls, and swims more slowly as the fish tires.
- Lean the other way with the move or look stick (or WASD) to tire the fish without letting the tension bar fill. A
  fish you do not counter drags the bobber out, up to a limit, and strains the line there. Walking and turning are
  locked during the fight.
- A fight lasts at least 8 seconds, and every fight ends with a tired fish: a good fight tires it at about 8 seconds
  and no fight lasts longer than 12. The fish cannot get away before it is tired. Once it is tired, hold the reel button to bring the
  bobber in; the fish is landed when the bobber is within 3 m of you. A tired fish cannot recover while you are
  reeling, only if you stop.
- Reeling a fish that still has fight in it hardly brings the bobber in and strains the line: a short mistake is
  forgiven, but holding the reel through pulls snaps it.
- The rod base follows your stick, keys or mouse as if the cat were moving it with its paws: it pulls and turns toward
  the direction you push, and springs back when you let go. The rod still bends so its tip always points at the
  bobber.

The fight values are under **Fight** in `Content/Aquatics/Fishing/Config/Fishing`. The rod is built by
**Cat-Quarium > Build Fishing Rod**, which makes the skinned rod mesh and fits it to the player.

## Computer
Press **E** at the backroom computer: the view moves up to the monitor and the mouse works its desktop. **E** or **Esc**
leaves. One player uses it at a time. The taskbar shows the Fins and the day, and holds **End of Day**.

- **Stock** lists each product's count on shelves and in crates, and orders crates.
- **Upgrades** is a skill tree with a **Business** tab (shared by everyone) and a **Personal** tab (your cat only). Tiers
  are bought in order, and both kinds are paid for with the business's Fins.
- **Bills** breaks down the [running costs](#running-costs) by the hour and by the day, and shows what today has used.
- **Hiring** puts up a job listing for a [hired worker](#hired-worker).

The desktop is `Content/Shop/Computer/UI/Computer.uxml`, drawn to a texture on the monitor (`ComputerDesktop`).

## Upgrades
| Upgrade | For | Effect |
| --- | --- | --- |
| Store Expansion I-III | Business | Opens a wing: first the east one, then two on the west |
| Breeding Room I-II | Business | Opens a room off the backroom with two [breeding tanks](#breeding), then doubles it and adds three |
| Enhanced Fishing Rod I-III | Personal | Quicker bites and reeling; Rare, then Epic, then Legendary fish bite |
| Enhanced Movement Speed | Personal | Faster walking and running |
| Enhanced Bike Speed I-II | Personal | A faster bicycle while you drive |
| Enhanced Bucket I-III | Personal | The bucket holds 8, 10, then 15 fish instead of 5 |

Names, prices and strengths are in `Content/Shop/Upgrades/Config/Upgrades`. Each species' rarity is in `Content/Aquatics/Fishing/Config/Fish/`; every water needs a
common one. The host can set a level for free with the console command `Set Upgrade <kind> <level>`.

The wings and breeding rooms are always there, shut off by walls that `UpgradeGate` removes. The lighting is baked once,
with those walls left out, so growing the shop needs no extra scenarios.

## Player menu
**Tab** opens a screen with two tabs (`PlayerMenuPanel`). It always opens on the first.

- **Inventory** lists the fish in your bucket, each of which you can release, and your key items: the equipment in your
  hotbar.
- **Store status** shows the shop's [reputation and decoration bonus](#reputation-and-decoration), and breaks down the shop's [running costs](#running-costs), as the computer's **Bills** app does. Where
  there is no shop it says so.

## Bucket
Each player has their own bucket (`PlayerFishBucket`). Your [menu](#player-menu) shows each fish in it. A full bucket
stops you casting. A save holding more fish than the bucket takes keeps them all; you cannot cast until there is room. The host keeps it across scene loads and drops it when you disconnect. Opening the menu does not
pause a fish on the line.

## Hotbar and equipment
The first slot is always empty paws. Four fishing rods stand on a rack in the Fish Shop's backroom: press **E** to take
one, select its slot, and fish. **G** drops the selected item where you look, or at your feet; never into water.
While carrying a crate or building, the hotbar is locked and the item is put away. A player who disconnects leaves
their equipment where they stood.

Each rod belongs to one rack position. Look at an empty position and press **E** to call its rod back from wherever it
lies. A rod in someone's hotbar cannot be recalled.

The slot count (2 to 9) is on `Content/Player/Equipment/Config/EquipmentCatalog`. New equipment needs an `EquipmentSO` in that
catalog, a world prefab with an `EquipmentPickup`, and an entry in the player's `PlayerHotbar` held visuals.

## Fins
The shop's money, shared by everyone and shown at the top right. A new game starts with 500 (`Content/Shop/Economy/Config/Economy`). Sales
to customers earn it and building spends it. The host can change it from the developer console with `Add Fins <amount>`.
Amounts are held as whole cents (`Money`), and config assets are written in Fins.

The balance goes below nothing only when the bills cannot be paid. A shop in debt cannot build, order or buy upgrades
until sales, or picking items up for their refund, bring it back.

## Running costs
The shop pays rent, electricity and water. The bill is taken when someone presses **End of Day**.

- **Electricity and water** are metered through the day, which is billed as 12 hours (one a minute at the current day
  length). Removing something stops it adding to the bill, but what it has already used is still owed. Ending the day
  early bills the remaining hours for whatever is still there, so keeping something all day always costs its full
  daily figure.
- **Rent** is a flat daily charge. An empty shop pays only this.

| Source | Rent a day | Electricity an hour | Water an hour |
| --- | --- | --- | --- |
| The shop itself | 20 | | |
| Cash register | | 0.35 | |
| Small tank | | 0.25 | 0.15 |
| Medium tank | | 0.40 | 0.35 |
| Large tank | | 0.65 | 0.60 |
| Store Expansion I, II, III | 30, 50, 80 | 0.80, 1.25, 1.65 | |
| Breeding Room I, II | 40, 60 | 1.25, 2.00 | 1.25, 2.00 |

Shelves cost nothing to run, and nor do personal upgrades. Each tier owned adds its own costs. The rent of the empty
shop and the hours in a day are in `Content/Shop/Economy/Config/Economy`; everything else is **Running Costs** on the item's asset in
`Content/Shop/Building/Config/` (tanks in `Content/Aquatics/Tanks/Config/`) or the tier in `Content/Shop/Upgrades/Config/Upgrades`. The build menu and the upgrade tree show what each will add.

## Opening the shop
The sign beside the Fish Shop door opens and closes the shop (look at it and press E). It starts closed, and ending the
day closes it. It also closes by itself when night falls, and cannot be opened again until the next morning. Customers
only come while it is open.

## Saving
Host from one of three slots: **New game**, or **Continue** where it was left. The host's game saves when a day ends,
when hosting stops and when the game is closed. It keeps what is built, shelf stock, tank fish (including breeding tanks), display tank layouts,
crates, the day and time, the Fins (or debt), the electricity and water used so far that day, whether the shop is open,
anything a customer had not yet paid for (it goes back on the shelves), the shop's upgrades, and each player's bucket
and personal upgrades (a joined player is recognised by an id kept on their machine). Player positions, rods and
bicycles start fresh.

Saves are `saves/slot1.json` to `slot3.json` in Unity's `persistentDataPath`, with the previous session's file beside
each as `.bak`. Assets are recorded by name: renaming or removing one drops its entries from old saves.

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

## Fish Shop and tanks
Walk into the Fish Shop and press **B** for the build menu, which has a tab for each category (gamepad: d-pad left and
right). Choose an item to place it: **left click** places it and keeps it selected, **right click** stops. **X** picks up
the item you look at. A see-through copy of the item shows where it will go, green if it fits and red if not. For things
placed on the floor, an arrow in front points the way they face. Floor items go anywhere that is clear, at any angle (**R** turns 15 degrees, Shift+R 5): nothing
snaps, but a spot touching a wall, other furniture, dirt or a doorway is refused. Tank shelves hold four tanks. Tanks go only into shelf slots. Only empty tanks, and shelves with no tanks, can be picked
up. Product shelves and the cash register (where customers pay) also go on the floor.

The **Decoration** tab holds potted plants, posters and a [display tank](#display-tank) on its own stand. Posters hang
flat on a wall at any height, but not over a window, over something else, or on a wall that an upgrade takes down (until
it is bought, that includes the main room's side walls).

Building costs Fins, and the build menu shows each price. What you cannot afford cannot be chosen or placed. Picking an
item up gives back its full price, so rearranging is free.

| Item | Fins |
|---|---|
| Tank shelf | 100 |
| Cash register | 150 |
| Small, medium, large tank | 50, 100, 200 |
| Product shelf | 120 |
| Potted cactus, fern, palm | 12, 15, 25 |
| Poster (fish, paw, reef) | 8 |
| Display tank | 120 |

A new shop's 500 Fins buy a tank shelf, a cash register and two small tanks, with 150 left. Prices are on the assets in
`Content/Shop/Building/Config/` and `Content/Aquatics/Tanks/Config/`.

Looking at a tank puts a circle on the crosshair with its name, water, space used and dirt. Tap **E** to open its
screen, where you move fish between it and your bucket, clean it (see Cleaning a tank) and price its fish. Or hold **E** for two choices
around the circle: **i** (the screen) and a sponge (clean it). The view stays still while they show; move the mouse or
right stick towards one and let go, or let go in the middle to do nothing.

### Cleaning a tank
As a tank gets dirty, an even green film grows over its glass. To scrape it off, choose the sponge, or press **Clean
tank** on its screen. The view moves up to the glass on your side. Hold left click, or the gamepad's south button, and
drag the scraper over it. Only that front pane needs doing; once nearly all the algae is off, the tank is clean. **E** or **Escape** stops
early, which leaves the tank as dirty as it was.

A tank with fish needs cleaning three times a day. It gets no dirtier once the day's clock has stopped at night.

A fish is accepted if there is space for its species and its water matches: salt and fresh never share a tank.

Everything is shared between players and decided by the host.

Tank sizes and limits are in `Content/Aquatics/Tanks/Config/`; each species' space and colour are on its fish asset. To add something
to the build menu, create a `PlaceableSO`, `TankSO` or `WallItemSO`, give it a category and a prefab, and add it to `BuildCatalog`.
New categories go in `PlaceableCategory`.

## Display tank
A tank you aquascape yourself, for looks. Tap **E** on it for the usual tank screen (add fish from your bucket, take them
back, clean it), then press **Decorate**. The camera moves up to the glass, with choices at the side:

- **Substrate**: gravel, white sand, black soil or coloured pebbles. Shape it by holding the button on it with a brush:
  **Raise**, **Lower**, **Smooth**, or **Level**, which pulls the ground to the height where the drag began (for
  terraces). **Moss** and **Grass** paint cover onto it, and **Erase** takes it off. **Reset ground** flattens it,
  keeping the paint.
- **Hardscape** and **Plants**: pick one and click on the ground to place it. Pieces ride up and down if the ground under
  them is reshaped. **Clear tank** (two clicks) takes them all out.
- A rock or piece of wood just placed gets a **gimbal**: drag the red ring to tip it forwards or back, the green one to
  spin it, the blue one to roll it sideways. **Shift** snaps to 15 degrees. Click any placed hardscape to get its gimbal
  back, or the ground to put it away. A selected plant gets just the green ring, since plants stay upright.
- To move something, press **Select / move** (or right click empty ground) to put down what you are placing, then drag
  it. This works on rocks, wood and plants. Whatever is selected has a thin orange outline.
- Each plant has three looks. With one chosen, press **V** or click its button again for the next.
- **Light**: the colour of the tank's lamp, or off.

| Decorating | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Sculpt, place or select | Left click (hold to sculpt) | South button |
| Move a piece | Drag it | Hold south on it, move the stick |
| Rotate with the gimbal | Drag a ring (Shift: snap) | Hold south on a ring, move the stick |
| Next look of the chosen plant | V | East button |
| Remove the piece pointed at, or put down the chosen one | Right click | West button |
| Turn a piece | R | Shoulders |
| Brush or piece size | Mouse wheel | D-pad up, down |
| Move the pointer | Mouse | Left stick |
| Done | E or Escape | Y |

Decorating is free. Its fish are not for sale: customers ignore them. They need the same cleaning as in any tank. It
costs nothing to run, and can be picked up once it holds no fish and no pieces.

Choices and limits are in `Content/Aquatics/Tanks/Config/Aquascape`. To add a rock or plant, make a prefab of one mesh with its pivot at its
base and no colliders, and add it to the list there; more looks go in its **Variants**. Each entry's `id` is what saves record, so do not change it.

## Fish quality
All fish are the same size. Each sells for its species' price times its quality, from 0x to 4x:
1 + base quality + condition + mutation.

* **Base quality** (0 to 1) is rolled when the fish is caught.
* **Condition** (-1 to 1) starts at 0. Whatever a fish loses comes off the best it can ever reach.
* **Mutation** (+1) is a rare colour, rolled when caught (`Content/Aquatics/Fishing/Config/Fishing` has the chance).

A tank with fish gets dirty; algae greens its glass and cleaning it (see Cleaning a tank) resets it. Fish gain condition
while the tank is under half dirty and lose it above that. Fish in a bucket do not change. Rates are in
`Content/Aquatics/Tanks/Config/TankCare`.

## Breeding
The Breeding Room upgrade puts tanks in the room off the backroom: two at level I and three more at level II. Use them
like any tank. They are fixed in place, their fish are not for sale, and they need the same cleaning.

A tank holding **exactly two fish of one species** breeds when the day ends, leaving 1 to 3 young in it, as many as there
is room for. The tank's screen says whether it will. Take the young out to sell them or to breed them; with more than
two fish in it, the tank does not breed. The parents can breed again every night.

* **Base quality** is the parents' average, up to 0.15 either way, so breeding your best fish pays off.
* **Rare colour** is as likely as for a caught fish with no rare parent, 25% with one and 50% with two.
* **Condition** starts at 0.

Brood size and these chances are in `Content/Aquatics/Breeding/Config/Breeding`, and the tank's space in
`Content/Aquatics/Tanks/Config/BreedingTank`. `BreedingRoom`, in the Fish Shop, holds where each tank stands.

## Prices
One price covers every item of a product or species, and is shared by all players. For a product, look at a stocked
shelf spot with empty hands and press **E**. For fish, use the price column of a tank holding that species. Starting
prices are on each product and fish asset; the highest allowed is in `Content/Shop/Economy/Config/Economy`. Prices change in steps down to 0.05.

Prices show in the world: a tag on the shelf edge under each stocked product, and tags low on a tank's glass for the
species inside (up to four lines, the last counting any that do not fit). Fish tags show the species price, not what a
particular fish is worth. Tags face both ways.

## Customers
Customers come while the shop is open, a **cash register** is placed and there is something to sell. Turn the register so
its arrow faces where customers should stand; you serve from the other side.

1. A cream cat walks in. The bubble over its head lists what it wants.
2. It takes products from shelves itself. For a fish it waits by the tank: put a matching fish in your bucket (from the
   tank or the lake), look at the cat, press **E** and choose one.
3. It queues at the register and puts its things on the counter. Press **E** on each to scan it, and again to bag it.
4. The cat lays its notes and coins on the counter. Press **E** at the register: the view moves over the till and the
   drawer opens. Click each note and coin to put it away.
5. Give change by clicking drawer slots; click a piece on the counter to put it back. The register's screen shows the
   total, what you received and the change due. Press **Done** on it. Too little is refused; any extra is lost to the
   shop. Notes and coins are 500, 200, 100, 50, 20, 10, 5, 2, 1, 0.50, 0.20, 0.10 and 0.05, and the drawer never runs
   out. What they look like is in `Content/Shop/Checkout/Config/Currency`.

Leaving the till keeps the money already put away; change lying out goes back in the drawer.

Cats only pick what no other cat is already after, so one goldfish is wanted by one cat at a time.

Dearer than the default price, a thing may be refused; at twice the default nobody buys it. The green bar is patience:
left waiting for a fish, a cat gives up on it; left in the queue or at the register, it walks out and its goods go back.
After closing, cats holding something may still pay. A register cannot be picked up while anyone is queuing at it.

Numbers, timings and tolerance are in `Content/Shop/Customers/Config/Customers`. The host can send one with `Spawn Customer` in the developer
console.

### How they decide
`Content/Shop/Customers/Config/CustomerVisit` is a Unity Behavior graph holding the order of a visit; double-click it to view or edit it, and
select a running customer on the host to watch it. Its nodes (`Customers/Nodes`) only call the matching step on
`Customer`.

## Reputation and decoration

The stars under your money are the shop's **reputation**, out of five. It starts at two and a half. Each customer rates
their visit as they leave, and the reputation moves a little way towards that rating, so it takes steady good service
to build up.

| Visit | Rating out of 100 |
|---|---|
| Paid and got everything | 100 |
| Paid, but missed some things | 50 to 100, by how much they got |
| Left with nothing: sold out, too pricey or nothing to their taste | 30 |
| Kept waiting too long | 0 |

Too little change takes 15 off. A dirty floor leaves 70% of any rating and a filthy one 40%; dirty tanks of fish for
sale take off up to 30%. Visits cut short by closing the shop do not count.

**Decorations** add a bonus:

- Potted plants add 3% and posters 2%. Each further copy of the same one is worth half the one before. Together they
  add 15% at most.
- A display tank adds 3%, and up to 12% more the better it is done up: six plants, three pieces of hardscape, some moss
  or grass and six fish. It loses the extra while dirty. A second display tank counts half.

| | Reputation, from no stars to five | Decoration bonus |
|---|---|---|
| How often customers come, and how many at once | 40% less to 50% more | |
| How many things they want | 25% less to 25% more | adds to it |
| How high a price they accept | 15% less to 15% more | adds to it |

A higher accepted price means you can raise your [price tags](#prices) before cats say "too pricey". The **Store
status** tab of the [player menu](#player-menu) shows where you stand. Numbers are in `Content/Shop/Reputation/Config/Reputation`, and what
each decoration is worth is on its asset in `Content/Shop/Building/Config`. In the developer console, `Set Reputation <0-100>` helps
with testing.

## Cleaning

Customers track mud in: walking around the shop floor, they now and then leave a patch of grime, and dirt landing on
the same patch builds it up. Two mops stand on the rack beside the fishing rods. With a mop in your paws, look at a
patch and **hold E**.

| Dirt on the floor | Effect |
|---|---|
| 10 or more | Customers say the shop is filthy and have 40% less patience |
| 20 or more | No new customers until you clean; a warning is shown |

Nothing can be built on top of a patch. Dirt is shared between players and saved. How often dirt appears, the
thresholds and the mopping time are in `Content/Shop/Cleaning/Config/Dirt`; the mud colour is on the `Content/Shop/Cleaning/Materials/Grime` materials. In the
developer console, `Add Dirt <count>` and `Clean Floor` help with testing.

## Hired worker
Post a job listing in the **Hiring** app. After a minute or three a cat replies with the daily wage they want; hire them
or turn them down and wait for another. They start the next morning, mop the floor, clean any tank that is getting
dirty (the breeding tanks too), and go home when night starts. The wage is taken at **End of Day**. **Let go** sends them
away for good, still paying for a day already started.

Names, messages, wages and working times are in `Content/Shop/Staff/Config/Worker`. In the developer console,
`Send Applicant` and `Start Shift` help with testing. The back room is its own NavMesh area, `Staff`, which customers and
townsfolk are kept out of.

## Music

`Content/Environment/Audio/Music/GameLoopMusic.wav` plays while you are in the world: it fades in when you host or join and fades
out when you leave. Each player hears their own.

To play music from code, pass a `MusicSO` (Create > Cat-Quarium > Music) to `CatQuarium.Audio.Music`:

```csharp
Music.Play(track); // crossfades from any other; does nothing if this one is already playing
Music.Stop();      // fades out
```

The asset holds the clip, volume, pitch, looping and fade length. Volume and pitch edits are heard at once. The game
loop's is `Content/Environment/Audio/Config/GameLoop`.

## Townsfolk
Grey cats wander the town: they walk to a spot, pause and pick another. They never go into the Fish Shop, which only
customers do (its floor is the `Shop` NavMesh area). They walk around buildings, and steer around players and each
other. They have no colliders, so they never block players, and they pass through bicycles and dropped things.
The host moves them; nothing is saved. They prefer pavements and crossings to walking along the road.

Their speed, pauses and range are in `Content/Environment/Npc/Config/TownNpc`; each one is an object under `Townsfolk` in the scene. Paths
use a NavMesh (AI Navigation package): run **Cat-Quarium > Bake NavMesh** after moving anything.
The walker's size is the agent type in **Window > AI > Navigation**.

## Day and night
A day runs morning, afternoon, night. Night darkens over its set length, then holds until someone presses **End of
Day** on the backroom computer's taskbar, which pays the [running costs](#running-costs) and starts the next morning for
everyone. The host runs the clock.

As the sun reaches the horizon the moon rises opposite it, giving a faint blue light with shadows, and stays up until the
day is ended. Its colour, strength, height, direction and the night sky's brightness are in `Content/Environment/Day/Config/Day`.

The bar at the top of the screen shows the day: each part as wide as it is long, a marker for the time now and the day
number.

Lengths, timed events, lighting and the sunrise, sun and moon icons are in `Content/Environment/Day/Config/Day`. To put your own icon on the
bar, give a timed event an **Icon** (any sprite); it sits under the bar at that time. A timed event has a name, a part of the day and how far through
it (0 to 1). Night events not yet reached when the day is ended are skipped.

### Event bus
`EventBus<T>` (in `Events/`) is a global channel per payload struct. It is local to each machine: the clock publishes
on all of them, so a reaction only the host may carry out must check for the server.

```csharp
private void OnEnable() => EventBus<DayEventReached>.Subscribe(OnDayEvent);
private void OnDisable() => EventBus<DayEventReached>.Unsubscribe(OnDayEvent);
EventBus<MyEvent>.Publish(new MyEvent());
```

The clock publishes `DayPhaseChanged` and `DayEventReached`. Someone joining mid-day hears the current part only.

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

Keep **Light Layers** off in the pipeline assets: with it on, point and spot lights gave no direct light in this
project. Materials are matte (smoothness 0, with specular highlights and environment reflections off); only the water is shiny.

## Developer console
Press `` ` `` in the Editor or a development build; release builds have none. `Help` lists the commands, Tab completes
them and Esc closes. While it is open the cat ignores input.

`Time Scale [scale]` (host only) speeds up or slows down the game, from 0 to 20; `Time Scale 1` is normal. It drives
the day clock for everyone, but other players' movement stays at normal speed. It resets when the host stops.

Adding commands is described in `Content/Core/DevConsole/README.md`; this game's own are in `Scripts/Core/DevCommands/`.

## Stock
Order crates in the computer's **Stock** app. Each costs its product's crate price and appears at once on one of eight
delivery spots. With all of them taken, nothing can be ordered until one is cleared.

Press **E** to pick a crate up, then aim at a product shelf spot and hold **left click** to unload (**right click** takes
items back). A spot holds one product. **E** puts the crate down on a floor or the desk; an empty crate disappears.

Fixed shelving in the backroom holds 18 crates. Aim at a free spot and press **E**; the crate squares itself on it. It
takes nothing but crates (dropped equipment lands at your feet) and cannot be moved. Its colliders carry
`ReservedSpot`.
While carrying you cannot fish or build. A player who disconnects drops their crate where they stood.

Products, with their crate prices and counts per crate and per spot, are in `Content/Shop/Stock/Config/`. To add one, create a `ProductSO` and add
it to `ProductCatalog`; give it a `visual` prefab (about 0.2 m wide, pivot at its base).

Bindings come from `Assets/InputSystem_Actions.inputactions` (the `Player` map).

## Tuning
Each feature keeps its settings in a `Config/` folder under `Content/`: `TownNpc` (how the townsfolk wander),
`PlayerMovement`, `Fishing` (cast, bite and reel values, bucket size, mutation chance and the fish list) and one asset per
species in `Content/Aquatics/Fishing/Config/Fish/`.

To add a fish, use **Create > Cat-Quarium > Fish**, give it one water type, and add it to the list in `Fishing`.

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

After changing the layout:
- **Cat-Quarium > Bake NavMesh** after moving anything people walk on or around. It bakes the whole shop as open and
  saves the scene. The area covered is set on the `TownNavMesh` object, which is also the middle of where townsfolk
  wander.
- **Cat-Quarium > Bake Lighting** (see Lighting).

Things that are linked by list, not found by themselves:
- A new street lamp's light and bulb go in the lists on the `StreetLamps` component.
- Player start points are in the `PlayerSpawner` on `NetworkManager`; the player limit is on its `Tugboat`.

## Roads and paths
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

## Code
`Scripts/` holds the code and `Content/` everything else, grouped the same way: a feature's prefabs, materials and
settings are under the same path in `Content/` as its code is in `Scripts/`. Namespaces follow the path below
`Scripts/` (`Scripts/Aquatics/Tanks` is `CatQuarium.Aquatics.Tanks`).

| Folder | Contents |
| --- | --- |
| `Player/` | `FirstPersonController` and the bases for screens, with and without tabs |
| `Player/Equipment/` | Hotbar, equipment pick-ups and the rod rack |
| `Player/Interaction/` | The interact button and the screens it opens |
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
| `Environment/Npc/` | The wandering townsfolk and their settings |
| `Environment/Vehicles/` | Bicycles: motor, wheels, lean, chase camera, the networked bike, the stand, the rider and no-riding zones |
| `Environment/World/` | `Road`, street lamps, `WaterBody`, water depth probe |
| `Core/DevCommands/` | This game's console commands and input blocking |
| `Core/DevConsole/` | The developer console, with no game code, and its tests |
| `Core/Events/` | `EventBus<T>` |
| `Core/Items/` | `Inventory<T>`, a generic size-limited list |
| `Core/Net/` | Co-op settings and the host/join menu |
| `Core/Save/` | Saving and loading |
| `Core/UI/` | The shared scrolling list and other UI pieces |
| `Editor/` | The road tool, the NavMesh and lighting bakes, and finding content by name |
| `Tests/EditMode/` | Road mesh, inventory, bucket store, fishing, tank, stock, hotbar, free placing, resting place, event bus, day, bicycle, save, money, till, price, quality, tank care, opening, wander point, upgrade, running cost, aquascaping, reputation, computer pointing, shop expansion and breeding rules |

Layouts are the `.uxml` files in each feature's `UI/` folder under `Content/` (the HUD's is in `Content/Core/UI/`);
change colours and sizes in `Game.uss` (screens) and `WorldText.uss` (signs and crate labels). Scripts find elements by
name, so keep the names when editing a layout. The developer console keeps its own styles in `Content/Core/DevConsole/`.

## Tests
Test Runner window (EditMode), or with the Editor open: `unity command test run --mode editor`.
