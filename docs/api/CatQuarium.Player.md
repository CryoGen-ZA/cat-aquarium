# CatQuarium.Player

[API index](README.md)

## FirstPersonController

```csharp
public class FirstPersonController : MonoBehaviour
```

Source: [FirstPersonController.cs](../../Assets/CatQuarium/Scripts/Player/FirstPersonController.cs)

First-person movement and look. Escape frees the cursor and a click captures it again. While seated, looking only records the direction, for whatever is filming the seat.

**Properties**

```csharp
public bool AcceptsInput { get; }
```

True while the cursor is captured, excluding the frame of the click that captured it.

```csharp
public bool MenuOpen { get; set; }
```

While set, the cursor is free and the player cannot move, look or capture the cursor.

```csharp
public bool LookLocked { get; set; }
```

While set, looking around does nothing: the mouse or stick is being used for something else.

```csharp
public bool MoveLocked { get; set; }
```

While set, walking input is ignored: the stick is being used for something else.

```csharp
public float LookYaw { get; }
```

Where a seated player is looking, in degrees around and down.

```csharp
public float LookPitch { get; }
```

```csharp
public float SpeedMultiplier { get; set; }
```

Scales walking and running.

**Methods**

```csharp
public void Sit(float yaw)
```

Stops walking and colliding until `Stand`.

```csharp
public void Stand(Vector3 preferred, Vector3 otherwise, float yaw)
```

Gets up at the first of two points with room for a cat.

```csharp
public void ClampPitch(float min, float max)
```

## HandUse

```csharp
public enum HandUse
```

Source: [PlayerHands.cs](../../Assets/CatQuarium/Scripts/Player/PlayerHands.cs)

What a cat's paws are busy with.

**Values**

```csharp
None
```

```csharp
Building
```

```csharp
Carrying
```

```csharp
Riding
```

## LocalPlayerSetup

```csharp
public class LocalPlayerSetup : NetworkBehaviour
```

Source: [LocalPlayerSetup.cs](../../Assets/CatQuarium/Scripts/Player/LocalPlayerSetup.cs)

Turns on input, camera, audio and HUD for this machine's own cat, and the visible body for everyone else's. The player prefab keeps all of these off until ownership is known.

**Methods**

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopClient()
```

## PlayerHands

```csharp
public class PlayerHands : MonoBehaviour
```

Source: [PlayerHands.cs](../../Assets/CatQuarium/Scripts/Player/PlayerHands.cs)

Lets one activity at a time use a player's paws.

**Properties**

```csharp
public HandUse Use { get; }
```

```csharp
public bool IsFree { get; }
```

**Events**

```csharp
public event Action Changed
```

Raised after the use changes.

**Methods**

```csharp
public bool TryTake(HandUse use)
```

Claims the paws. Fails if something else has them.

```csharp
public void Release(HandUse use)
```

Frees the paws if `use` has them.

## PlayerMenu

```csharp
public abstract class PlayerMenu : MonoBehaviour
```

Source: [PlayerMenu.cs](../../Assets/CatQuarium/Scripts/Player/PlayerMenu.cs)

Base for screens that take over the cursor. Only one can be open at a time.

**Properties**

```csharp
protected bool IsOpen { get; }
```

```csharp
protected FirstPersonController Player { get; }
```

```csharp
protected VisualElement Panel { get; }
```

This screen's element in the document, null while the document is disabled.

```csharp
protected abstract string PanelName { get; }
```

The name of this screen's element in the document.

**Methods**

```csharp
protected bool TryOpen()
```

Opens the screen unless another one is open.

```csharp
protected void Close()
```

```csharp
protected virtual void OnClosed()
```

Called after `Close` has closed the screen.

```csharp
protected void CoverHud(bool cover)
```

For screens that look at the world: hides the rest of the HUD, which would lie over it.

```csharp
protected void Hide()
```

## PlayerMovementSO

```csharp
public class PlayerMovementSO : ScriptableObject
```

Source: [PlayerMovementSO.cs](../../Assets/CatQuarium/Scripts/Player/PlayerMovementSO.cs)

Tuning for the first-person controller.

**Properties**

```csharp
public float WalkSpeed { get; }
```

```csharp
public float SprintSpeed { get; }
```

```csharp
public float JumpHeight { get; }
```

```csharp
public float Gravity { get; }
```

```csharp
public float MouseSensitivity { get; }
```

```csharp
public float StickSensitivity { get; }
```

```csharp
public float PitchLimit { get; }
```

```csharp
public float MaxWadeDepth { get; }
```

## SelectionInput

```csharp
public class SelectionInput
```

Source: [SelectionInput.cs](../../Assets/CatQuarium/Scripts/Player/SelectionInput.cs)

Choosing one of a row of things with number keys, the mouse wheel or previous and next buttons.

**Methods**

```csharp
public void Enable()
```

```csharp
public bool TryRead(int current, int count, out int selected)
```

Reads this frame's choice. Stepping wraps round; a number past the end is ignored.

- Returns: True if the selection changed.

```csharp
public static int Wrap(int position, int count)
```

Brings a position that has stepped off either end back round.

## TabbedMenu

```csharp
public abstract class TabbedMenu : PlayerMenu
```

Source: [TabbedMenu.cs](../../Assets/CatQuarium/Scripts/Player/TabbedMenu.cs)

A screen split into tabs, opened and closed by one action, with two more to step between the tabs.

**Properties**

```csharp
protected int CurrentTab { get; }
```

```csharp
protected abstract string TabViewName { get; }
```

The name of the `TabView` in this screen's element.

```csharp
protected abstract int TabCount { get; }
```

```csharp
protected virtual bool CanOpen { get; }
```

```csharp
protected virtual int OpeningTab { get; }
```

The tab shown when the screen opens: the one last used unless overridden.

**Methods**

```csharp
protected virtual void OnEnable()
```

```csharp
protected virtual void OnDisable()
```

```csharp
protected abstract void SetUpTabs(TabView tabs)
```

Called on enable to find or create what the tabs hold.

```csharp
protected abstract void OnOpened()
```

Called after the screen has opened, before its tab is shown.

```csharp
protected abstract void OnTabShown(int tab)
```

Called when a tab comes into view on the open screen. May be called again for the tab already shown.

## ViewGlide

```csharp
public class ViewGlide
```

Source: [ViewGlide.cs](../../Assets/CatQuarium/Scripts/Player/ViewGlide.cs)

Moves the player's camera smoothly to something being used, and back to the cat's eyes afterwards.

**Constructors**

```csharp
public ViewGlide(Camera view)
```

**Methods**

```csharp
public void Begin()
```

Starts a move from wherever the camera is now. Call before changing where `Update` aims.

```csharp
public void Update(Pose? target, float seconds)
```

Call every frame. Null aims back at the eyes.
