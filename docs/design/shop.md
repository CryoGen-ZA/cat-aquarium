# The shop

[Documentation index](../README.md)

## Opening the shop
The sign beside the Fish Shop door opens and closes the shop (look at it and press E). It starts closed, and ending the
day closes it. It also closes by itself when night falls, and cannot be opened again until the next morning. Customers
only come while it is open.

## Fish Shop and tanks
Walk into the Fish Shop and press **B** for the build menu, which has a tab for each category (gamepad: D-pad up,
then the shoulder buttons). Choose an item to place it: **left click** places it and keeps it selected, **right click** stops. A see-through copy of the item shows where it will go, green if it fits and red if not. For things
placed on the floor, an arrow in front points the way they face. Floor items go anywhere that is clear, at any angle (**R** turns 15 degrees, Shift+R 5; on a gamepad, the right and left shoulder): nothing
snaps, but a spot touching a wall, other furniture, dirt or a doorway is refused. Tank shelves hold four tanks. Tanks go only into shelf slots.  Product shelves and the cash register (where customers pay) also go on the floor.

The **Decoration** tab holds potted plants, posters and a [display tank](#display-tank) on its own stand. Posters hang
flat on a wall at any height, but not over a window, over something else, or on a wall that an upgrade takes down (until
it is bought, that includes the main room's side walls).

Building costs Fins, and the build menu shows each price. What you cannot afford cannot be chosen or placed. Moving is free.

### Moving and selling
**X** picks up the item you look at to move it, along with whatever it holds: a tank keeps its fish, a shelf its stock and a
tank shelf its tanks. **Left click** puts it down, **right click** leaves it where it was, and **R** turns it. Tanks move
between shelf slots. A cash register cannot be moved while anyone is queuing or serving at it.

To sell, open the build menu's **Sell** tab, press **Start selling**, then left click items; right click stops. Selling
gives back the full price, and needs the item to be empty: no fish, stock, tanks, decor or queue.

Only things from the build menu can be moved or sold.

| Item | Fins |
|---|---|
| Tank shelf | 100 |
| Cash register | 150 |
| Small, medium, large tank | 50, 100, 200 |
| Product shelf | 120 |
| Potted cactus, fern, palm | 12, 15, 25 |
| Poster (fish, paw, reef) | 8 |
| Delivery board | 30 |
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
| Rotate with the gimbal | Drag a ring (Shift: snap) | Hold south on a ring, move the stick (left trigger: snap) |
| Next look of the chosen plant | V | D-pad left, right |
| Remove the piece pointed at, or put down the chosen one | Right click | West button |
| Turn a piece | R | Shoulders |
| Brush or piece size | Mouse wheel | D-pad up, down |
| Move the pointer | Mouse | Left stick |
| Done | E or Escape | Y or B |

Decorating is free. Its fish are not for sale: customers ignore them. They need the same cleaning as in any tank. It
costs nothing to run, and can be sold once it holds no fish and no pieces.

Choices and limits are in `Content/Aquatics/Tanks/Config/Aquascape`. To add a rock or plant, make a prefab of one mesh with its pivot at its
base and no colliders, and add it to the list there; more looks go in its **Variants**. Each entry's `id` is what saves record, so do not change it.

## Computer
Press **E** at the backroom computer: the view moves up to the monitor and the mouse works its desktop, or a pointer moved with the left stick and clicked with A. **E** or **Esc**
leaves. One player uses it at a time. The taskbar shows the Fins and the day, and holds **End of Day**.

- **Stock** lists each product's count on shelves and in crates, and orders crates.
- **Upgrades** is a skill tree with a **Business** tab (shared by everyone) and a **Personal** tab (your cat only). Tiers
  are bought in order, and both kinds are paid for with the business's Fins.
- **Bills** breaks down the [running costs](economy.md#running-costs) by the hour and by the day, and shows what today has used.
- **Hiring** puts up a job listing for a [hired worker](#hired-worker).

The desktop is `Content/Shop/Computer/UI/Computer.uxml`, drawn to a texture on the monitor (`ComputerDesktop`).

## Player menu
**Tab** opens a screen with three tabs (`PlayerMenuPanel`). It always opens on the first.

- **Inventory** lists the fish in your bucket, each of which you can release, and your key items: the equipment in your
  hotbar.
- **Store status** shows the shop's [reputation and decoration bonus](#reputation-and-decoration), and breaks down the shop's [running costs](economy.md#running-costs), as the computer's **Bills** app does. Where
  there is no shop it says so.
- **Fishdex** shows [every species and what you have caught](fishing.md#fishdex).

## Stock
Order crates in the computer's **Stock** app. A crate holds exactly enough to fill one shelf spot. Only fish food, gravel
bags and nets can be ordered at first; the shop's [Stock Range upgrades](economy.md#upgrades) unlock the rest, and a
locked product is not listed. Each crate costs its product's crate price, paid when you order. Orders wait
about 15 seconds (`TruckSO.dispatchSeconds`) so that you can add more, then a **delivery truck** sets off. It drives along
the road, turns, and reverses into the yard behind the shop, rear to the back door, and puts the crates on its bed (up to
12, `TruckSO.capacity`; a thirteenth order is refused until the next truck). The truck **does not leave until every
crate has been taken off its bed**: carry them in through the back door, or put them down off the bed. A crate you are
carrying across the bed still counts. Once it is empty it pulls out and drives away; if there are more orders, another
truck comes. The Stock app says where the truck has got to. Orders and a parked truck are saved (`SavedDelivery`).

Host-only: the truck is host-driven (`StockDelivery`, `DeliveryTruck`) and moves for clients with a NetworkTransform. The
route is four points under the `StockDelivery` scene object (`TruckStart`, `TruckTurn`, `TruckPark`, `TruckExit`); the
turn point must lie in line with the parking spot, since the truck reverses between them. The corridor between the two
parked cars at the yard is about 2.2 m wide, so the truck is 1.9 m. In the developer console, `Call Truck` sends the waiting orders now and
`Send Truck` takes the truck away at once.

Press **E** to pick a crate up, then aim at a product shelf spot and hold **left click** to unload (**right click** takes
items back). A spot holds one product. **E** puts the crate down on a floor or the desk. An emptied crate stays, as a generic crate: carry it to a shelf spot and hold **right click** to take that spot's items back into it. Aim at the green **dustbin** in the yard behind the shop while carrying an empty crate and press **E** to throw it away (a crate with items in it is refused).

### Feeding

Each tank with fish needs feeding twice a day: once in the **morning** and once at **night**. A tank that is waiting shows
"Hungry" on its wheel. Hold **E** on it and choose **Feed**, at the top of the wheel (dimmed while the tank is not
hungry); no equipment is needed. The camera moves to the glass with a bottle of flakes above the water, which follows the
mouse (or the left stick). A sharp jerk downwards shakes out flakes, which float in the water; slow or sideways movement
gives nothing. Enough jerks fill the meter. **E** or **Esc** stops. Anyone can feed a tank, and the first to finish counts for everyone.

A window that closes with the tank unfed (the afternoon begins, or the next morning) costs every fish in it condition
(`TankCareSO.missedFeedLoss`, a quarter by default). No fish die. The tank remembers which window it was fed in and
which it has counted, and both are saved (`SavedFeeding`); a save from before feeding counts from the day it loads.
The rules, window numbering and the jerk counter are in `FeedingRules.cs`. A jerk's distance, speed and count are in the
`TankCare` config.

Fixed shelving in the backroom holds 18 crates. Aim at a free spot and press **E**; the crate squares itself on it. It
takes nothing but crates (dropped equipment lands at your feet) and cannot be moved. Its colliders carry
`ReservedSpot`.
While carrying you cannot fish or build. A player who disconnects drops their crate where they stood.

Products, with their crate prices, counts per spot (which is also what a crate holds) and unlock tiers, are in `Content/Shop/Stock/Config/`. To add one, create a `ProductSO` and add
it to `ProductCatalog`; give it a `visual` prefab (about 0.2 m wide, pivot at its base).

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
2. It takes products from shelves itself. For fish it waits by a tank. Look at the cat and press **E** to
   [net and bag a fish](#netting-and-bagging).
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
After closing, cats holding something may still pay. A register cannot be sold while anyone is queuing at it.

Numbers, timings and tolerance are in `Content/Shop/Customers/Config/Customers`. The host can send one with `Spawn Customer` in the developer
console.

### Netting and bagging

Press **E** on the waiting cat (**Y** on gamepad). If you have a suitable fish in your bucket you can choose it
instead of netting one. Otherwise the camera moves straight to the glass. The net comes with the interaction.

* **Net.** Move the mouse or left stick over a swimming fish. The rim turns green over a fish and the hint shows
  its species, rarity, water and space. Fish speed up under the net. Click or press **A** to scoop. A miss or the
  wrong fish costs no stock. Try again.
* **Recommend.** About 35% of fish requests ask a question in place of naming a species. Choose a fish that fits
  the customer's clue about water, rarity or space. The customer reserves one suitable species and can accept
  a different one if the price suits them and it is free of other claims.
* **Bag.** Hold left click or **A** and release when the water reaches the green band. The bag fills in 2.2 seconds.
  The perfect range is 55–80%. Early or late releases still work and the bag corrects the level automatically.

A successful recommendation, a correct first scoop and a perfect fill each earn a 1 Fin tip at checkout.
Tips are separate from change. **E**, **Y** or **Esc** before sealing cancels without moving a fish. The host checks
the order and the original fish before transferring it to the customer, so only one player can complete each order.
The **Fish service** section of `Content/Shop/Customers/Config/Customers` controls frequency, net size, timing and tips.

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
the same patch builds it up. Two brooms stand on the rack beside the fishing rods. With a broom in your paws, look at
a patch and **hold E** to sweep it into your **dustpan**. The dustpan holds 6 layers of dirt (`DirtSO.dustpanCapacity`)
and, when it will not take the next patch, the prompt says so. Walk out of the **back door** in the backroom wall (it
leads to a yard behind the shop), aim at the **dustbin** there and press **E** to empty it. The dustpan is yours alone,
is not saved, and does not stop you carrying a crate or a rod. (The old mop is the same equipment item, renamed, so
saved hotbars keep working.)

| Dirt on the floor | Effect |
|---|---|
| 10 or more | Customers say the shop is filthy and have 40% less patience |
| 20 or more | No new customers until you clean; a warning is shown |

Nothing can be built on top of a patch. Dirt is shared between players and saved. How often dirt appears, the
thresholds and the sweeping time and dustpan size are in `Content/Shop/Cleaning/Config/Dirt`; the mud colour is on the `Content/Shop/Cleaning/Materials/Grime` materials. In the
developer console, `Add Dirt <count>` and `Clean Floor` help with testing.

## Deliveries

A **Delivery board** (Decoration tab, hangs on a wall) posts bicycle jobs. Every 45 seconds (`DeliverySO.postSeconds`)
it adds one for a random door in town (a `DeliveryStop` inside each shop and house prefab, named after the building),
up to four at a time. Each job shows the door, its pay and the time allowed. The pay and the time grow
with the distance from the board.

Press **E** at the board and take a job (one job per player, hands free). A **parcel** (a brown crate) appears in your
hands. Carry it on foot, or aim at a bicycle and press **E** to load it on the back seat (a loaded bicycle takes no
passenger; **E** on the parcel takes it off again). A line at the top of the screen shows where to go and the time left.
Only the courier sees where the door is (`DeliveryMarker`): a marker with the building's name and distance, which turns into
an arrow at the screen's edge while the door is out of view, and a pillar of light standing at the door.
Get the parcel to within 3 m of the door, in your hands or on the bicycle you are riding: it pays at once. The parcel
cannot be shelved or thrown away, and is removed when the job ends. The pay
comes with a **tip** that is as large as the pay for an instant delivery and falls to nothing as the time runs out. Running late
still pays the base amount; there is no penalty. Jobs on the board and your accepted job are not saved: they start afresh
on loading. The board itself is placed and saved like any other item. All of the numbers are in
`Content/Shop/Deliveries/Config/Deliveries`.

## Hired worker
Post a job listing in the **Hiring** app. After a minute or three a cat replies with the daily wage they want; hire them
or turn them down and wait for another. They start the next morning, mop the floor, clean any tank that is getting
dirty (the breeding tanks too), and go home when night starts. The wage is taken at **End of Day**. **Let go** sends them
away for good, still paying for a day already started.

Names, messages, wages and working times are in `Content/Shop/Staff/Config/Worker`. In the developer console,
`Send Applicant` and `Start Shift` help with testing. The back room is its own NavMesh area, `Staff`, which customers and
townsfolk are kept out of.
