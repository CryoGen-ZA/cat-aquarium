# Fishing and fish

[Documentation index](../README.md)

## Casting and fighting
Hold to charge a cast and release to throw. The bobber has to land at least 12 m from you, so a weak cast fails with
"Cast farther out." Click when the bobber dips to hook the fish, then fight it.

- One bar shows the tension of the line, from green to red. Full tension snaps the line.
- The fish pulls from the moment it is hooked, left or right, and the bobber swims off that way. It picks a side
  again every 1 to 5 seconds, turns back at the edge of its range or of the water, and swims more slowly as it
  tires. A tired fish stops pulling.
- Lean the other way with the move or look stick (or WASD) to tire the fish without letting the tension bar fill. A
  fish you do not counter drags the bobber out, up to a limit, and strains the line there. Walking and turning are
  locked during the fight.
- Every fish tires: after 8 seconds at the soonest, with a good fight, and 12 at the latest. Once it is tired, hold the reel button to bring the
  bobber in; the fish is landed when the bobber is within 3 m of you. A tired fish cannot recover while you are
  reeling, only if you stop.
- Reeling a fish that still has fight in it hardly brings the bobber in and strains the line: a short mistake is
  forgiven, but holding the reel through pulls snaps it.
- The rod base follows your stick, keys or mouse as if the cat were moving it with its paws: it pulls and turns toward
  the direction you push, and springs back when you let go. The rod still bends so its tip always points at the
  bobber.

The fight values are under **Fight** in `Content/Aquatics/Fishing/Config/Fishing`. The rod is built by
**Cat-Quarium > Build Fishing Rod**, which makes the skinned rod mesh and fits it to the player.

A catch is announced by a banner with the fish turning beside its name and quality (`CatchBanner`).

## Fishing hotspots

With a rod equipped, face open water and look for two concentric rings and a moving ripple. Cast into the outer
ring to cut the bite wait to 45% of normal. Land inside the small centre ring to also roll base quality between
0.25 and 1. Gold rings add 20 percentage points to the mutation chance anywhere inside, including the centre.
The usual minimum cast distance, water and rod rules still apply. The fishing prompt confirms a hit.

The host looks for clear water ahead of each angler every two seconds and shares the rings with everyone.
Anyone can use them. A patch moves on after three successful catches, about 90 seconds, or when its angler goes
out of range or leaves. A cast keeps its bonuses even if the rings vanish during the fight.
Tune the **Hotspots** fields in `Content/Aquatics/Fishing/Config/Fishing`.

## Bucket
Each player has their own bucket (`PlayerFishBucket`). Your [menu](shop.md#player-menu) shows each fish in it. A full bucket
stops you casting. A save holding more fish than the bucket takes keeps them all; you cannot cast until there is room. The host keeps it across scene loads and drops it when you disconnect. Opening the menu does not
pause a fish on the line.

## Hotbar and equipment
The first slot is always empty paws. Four fishing rods stand on a rack in the Fish Shop's backroom: press **E** to take
one, select its slot, and fish. **G** drops the selected item where you look, or at your feet; never into water.
While carrying a crate or building, the hotbar is locked and the item is put away. A player who disconnects leaves
their equipment where they stood.

With an item in your paws, look at any empty rack position for that kind of item and press **E** to put it back.

Each rod belongs to one rack position: the one it was last put back on, so putting one on another's position swaps the two
over. With empty paws, look at an empty position and press **E** to call its rod back from wherever it lies. A rod in
someone's hotbar cannot be recalled. Brooms work the same way.

The slot count (2 to 9) is on `Content/Player/Equipment/Config/EquipmentCatalog`. New equipment needs an `EquipmentSO` in that
catalog, a world prefab with an `EquipmentPickup`, and an entry in the player's `PlayerHotbar` held visuals.

## Fishdex
The third tab of the [player menu](shop.md#player-menu) lists every species (`FishdexView`). One you have not caught is a
silhouette named "???", with only the water it lives in and the rod it takes. Catching one reveals its name, description,
rarity, price, tank space, how many you have caught, your best quality and whether you have had its rare colour. Each
player has their own, kept by the host and saved with their bucket. Only fish landed on the line count, not ones taken
from a tank. The descriptions are on each species' `FishSO`.

In the [developer console](../development.md#developer-console), `Set Fishdex <fish|all> [on|off]` (host only) unlocks or
locks entries without fishing, using the species' asset name, e.g. `Set Fishdex NeonTetra`.

## Fish quality
All fish are the same size. Each sells for its species' price times its quality, from 0x to 4x:
1 + base quality + condition + mutation.

* **Base quality** (0 to 1) is rolled when the fish is caught.
* **Condition** (-1 to 1) starts at 0. Whatever a fish loses comes off the best it can ever reach.
* **Mutation** (+1) is a rare colour, rolled when caught (`Content/Aquatics/Fishing/Config/Fishing` has the chance).

A tank with fish gets dirty; algae greens its glass and cleaning it (see Cleaning a tank) resets it. Fish gain condition
while the tank is under half dirty and lose it above that. Fish in a bucket do not change. Rates are in
`Content/Aquatics/Tanks/Config/TankCare`.

## Rod-limited fish and the collector

Rarity limits what a rod can catch: each rod upgrade lets the next rarity bite. A species can also have a **rod limit**
(`FishSO.maxRodLevel`, -1 for none). Such a fish ignores rarity and bites only for rods up to that upgrade level, so a
better rod can no longer hook it. **Moonlit Loach** (Lake, Rare, limit 0) is the starter-rod-only fish.

The **Fish Collector** asks for one such fish at a time (state in `FishRequestLedger`; dev console: Call Collector). When a
request is due to be made, `CollectorSpawner` rolls `visitChance` every `checkSeconds` while the shop is open, and they walk
in like a customer. Talk to them and agree to find one: they leave, and come back on the due day, `deadlineDays` (2) later, whether
or not the shop is open, waiting until that day ends. Talk to them again to hand the fish over from your bucket (then, or once you have accepted, if
you already have one) and they pay `rewardMultiplier` (4x) its worth, quality included. An offer nobody accepts within `visitSeconds`,
or before the shop closes, is dropped. A request with no fish by the end of its due day lapses. Either way a new one is
offered after `cooldownDays`. Only fish the weakest rod among the players can still catch are
asked for, so nothing unfillable is requested (if every player has upgraded past the limit, no request is made).
An accepted request is saved (`SavedFishRequest`); an older save starts with a fresh one.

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
