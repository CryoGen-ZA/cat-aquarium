# Controls, co-op and saving

[Documentation index](../README.md)

## Controls
| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move / look | WASD / mouse | Left / right stick |
| Sprint | Hold Shift | Left stick press, on and off |
| Jump | Space | A |
| Cast, strike, reel | Left click | Right trigger |
| Open / close your [menu](shop.md#player-menu) | Tab | Select (View) |
| Close a screen | Escape | B |
| In your menu or the build menu: change tab | Click the tab | Left / right shoulder |
| In a menu: move the selection / choose / scroll | Mouse | Left stick or D-pad / A / right stick |
| At a tank: open its screen / choose from its wheel | Tap E / hold E, move the mouse, let go | Tap / hold Y, left stick, let go |
| In a dialogue: continue | E or Escape | Y or B |
| In a dialogue: choose an answer | A, B or C, or click it | Left stick or D-pad, A |
| Use the computer, pick up a rod, pick up or put down a crate | E | Y |
| At the computer: point / click / leave | Mouse / left click / E or Escape | Left stick / A / Y or B |
| At a waiting cat, start fish service or cancel | E | Y |
| Aim the net and scoop | Mouse, left click | Left stick, A |
| Fill the bag and seal it | Hold and release left click | Hold and release A |
| At a till: pick up money, give change, press Done / leave | Left click / E or Escape | Left stick moves the pointer, A / Y or B |
| Choose a hotbar slot | 1-9, mouse wheel | D-pad left, right |
| Drop the selected item | G | D-pad down |
| Carrying a crate: stock the aimed shelf spot / take back (hold) | Left / right click | Right / left trigger |
| Build menu (inside the Fish Shop) | B | D-pad up |
| Rotate / by a finer step | R / Shift+R | Right shoulder / left shoulder |
| Place / cancel placing | Left / right click | Right / left trigger |
| Move a placed item | X | Right stick press |
| Sell an item (Sell mode, from the build menu) | Left click | Right trigger |
| Get on / off a bicycle | E | Y |
| Driving a bicycle: pedal / reverse / steer | W / S / A, D | Right trigger / none / left stick |
| Driving a bicycle: brake / pedal hard | Space / hold Shift | Left trigger / left stick press, on and off |
| Free the cursor | Escape (click, or A on a gamepad, to capture it again) | |

Bindings come from `Assets/InputSystem_Actions.inputactions` (the `Player` map). Gamepad buttons are named as on an Xbox
controller. X does something only while [aquascaping](shop.md#display-tank), and Start is not used.

On a gamepad, sprint also turns itself off when you stop walking or pedalling. The triggers pedal and brake harder the
further they are squeezed.

Prompts name the controls of whichever device was used last, and use a PlayStation controller's own names for its buttons.
In a dialogue, B goes on like Y and does nothing on a question, so that an answer is never skipped.

## Main menu

- **Play → Start** opens the three existing save slots. Choose Continue or New game. Replacing or deleting
  a save requires confirmation.
- **Play → Join** opens the Steam friends list in desktop builds. In the Editor it connects directly to a
  local host at `127.0.0.1`. Opening the friends list does not establish a FishNet session. Steam lobby and
  invitation handling are not integrated yet.
- **Customise** is reserved for character creation and currently disabled.
- **Settings** opens with the display controls for resolution, frame rate, brightness and contrast.
  Preview graphics in town or at the reserve. Choose Ultra, High, Medium, Low or Steam Deck without
  changing display settings. **Shadows** adjusts distance, resolution and cascades together.
  **Vegetation View Distance** sets the range for grass, flowers and trees. **Model Quality** controls
  how far away models keep their detail. Toggle **Clouds** on any preset. Low and Steam Deck start
  with clouds off. **Apply** saves changes on this device, **Back** cancels
  the preview, and **Defaults** stages the starting settings for review. Resolution changes take effect in
  standalone builds. The Unity Editor controls its own Game view size.
- **Quit** exits the game or stops Play Mode in the Editor.

## Co-op

One player hosts. FishNet uses the UDP port in `Content/Core/Net/Config/Coop` (7770 by default).
Up to four players can share a session (see [Editing the world](../development.md#editing-the-world)).
When the host leaves, everyone returns to the menu.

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
