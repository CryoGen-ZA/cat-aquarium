# Controls, co-op and saving

[Documentation index](../README.md)

## Controls
| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move / look | WASD / mouse | Left / right stick |
| Sprint / jump | Shift / Space | Left stick press / A |
| Cast, strike, reel | Left click | X |
| Open / close your [menu](shop.md#player-menu) | Tab | Select |
| In your menu or the build menu: change tab | Click the tab | D-pad left, right |
| At a tank: open its screen / choose from its wheel | Tap E / hold E, move the mouse, let go | Tap / hold Y, right stick |
| Use the computer, pick up a rod, pick up or put down a crate | E | Y |
| At a waiting cat, start fish service or cancel | E | Y |
| Aim the net and scoop | Mouse, left click | Left stick, A |
| Fill the bag and seal it | Hold and release left click | Hold and release A |
| At a till: pick up money, give change, press Done / leave | Left click / E or Escape | Left stick moves the pointer, south button / Y |
| Choose a hotbar slot | 1-9, mouse wheel | D-pad left, right |
| Drop the selected item | G | D-pad down |
| Carrying a crate: stock the aimed shelf spot / take back (hold) | Left / right click | Right / left trigger |
| Build menu (inside the Fish Shop) | B | Left shoulder |
| Rotate | R | Right shoulder |
| Place / cancel placing | Left / right click | Right / left trigger |
| Move a placed item | X | Right stick press |
| Sell an item (Sell mode, from the build menu) | Left click | Right trigger |
| Get on / off a bicycle | E | North button |
| Driving a bicycle: pedal and reverse, steer / brake / pedal hard | W, S, A, D / Space / Shift | Left stick / south button / left stick press |
| Free the cursor | Escape (click to capture again) | |

Bindings come from `Assets/InputSystem_Actions.inputactions` (the `Player` map).

## Co-op
One player hosts. Others type the host's IP address and click **Join** (default port 7770, UDP; over the internet the
host must forward it). Settings are in `Content/Core/Net/Config/Coop`. Up to 4 players (see [Editing the world](../development.md#editing-the-world)). Closing the game leaves the session, and if the
host leaves everyone is returned to the menu.

| Thing | Decided by |
| --- | --- |
| Movement and look | Each player's machine (`NetworkTransform`) |
| Casting, bobber, bites, reeling | Each player's machine (`FishingController` runs `FishingSession`). The host passes the line on to the others and puts each catch in the bucket |
| Hotspots | Host places and retires shared rings. Each angler scores their own landing |
| Fish orders | Host checks the requested traits and stock and pays tips at checkout. The serving player controls the net and fill timing |
| Fish buckets | Host (`FishBucketStore`); only the owner receives their contents |
| Upgrades | Host (`BusinessUpgrades` for the shop, `PlayerUpgrades` for each cat) |
| Who is on the computer | Host (`ComputerTerminal`), one player at a time |
| Who is at a till, and what is in its drawer | Host (`Till`), one cashier at a time. Change laid out is only seen by the cashier |

Everything stays in one scene, so players can be anywhere in it at once. The player is `Content/Player/Prefabs/Player.prefab`;
`LocalPlayerSetup` turns on input, camera and HUD only for your own cat.

To test two players on one computer, use **Window > Multiplayer > Multiplayer Play Mode**: host in the main Editor and
join with `localhost` from a virtual player.

## Saving
Host from one of three slots: **New game**, or **Continue** where it was left. The host's game saves when a day ends,
when hosting stops and when the game is closed. It keeps what is built, shelf stock, tank fish (including breeding tanks), display tank layouts,
crates, the day and time, the Fins (or debt), the electricity and water used so far that day, whether the shop is open,
anything a customer had not yet paid for (it goes back on the shelves), the shop's upgrades, and each player's bucket
and personal upgrades (a joined player is recognised by an id kept on their machine). Player positions, rods and
bicycles start fresh.

Saves are `saves/slot1.json` to `slot3.json` in Unity's `persistentDataPath`, with the previous session's file beside
each as `.bak`. Assets are recorded by name: renaming or removing one drops its entries from old saves.
