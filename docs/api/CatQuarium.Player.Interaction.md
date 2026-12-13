# CatQuarium.Player.Interaction

[API index](README.md)

## IInteractable

```csharp
public interface IInteractable
```

Source: [IInteractable.cs](../../Assets/CatQuarium/Scripts/Player/Interaction/IInteractable.cs)

Something the interact button acts on.

**Methods**

```csharp
string GetPrompt(PlayerInteractor who)
```

What pressing the button would do, or null if nothing right now. Read every frame, so don't build it here.

```csharp
void Interact(PlayerInteractor who)
```

## InteractionPanel

```csharp
public abstract class InteractionPanel : PlayerMenu, IInteractable
```

Source: [InteractionPanel.cs](../../Assets/CatQuarium/Scripts/Player/Interaction/InteractionPanel.cs)

A screen opened by interacting with something, and closed by pressing the button again.

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
protected bool TryOpenPanel()
```

```csharp
protected override void OnClosed()
```

## PlayerInteractor

```csharp
public class PlayerInteractor : MonoBehaviour
```

Source: [PlayerInteractor.cs](../../Assets/CatQuarium/Scripts/Player/Interaction/PlayerInteractor.cs)

The local player's interact button: acts on what they look at, and says what it will do.

**Properties**

```csharp
public FirstPersonController Player { get; }
```

```csharp
public PlayerHands Hands { get; }
```

```csharp
public IInteractable Override { get; set; }
```

While set, the button goes here wherever the player looks: an open screen, or a carried object.

```csharp
public IInteractable Target { get; }
```

What the player is looking at and the button would act on. Null while it is overridden or input is off.

## RadialChoice

```csharp
public static class RadialChoice
```

Source: [RadialChoice.cs](../../Assets/CatQuarium/Scripts/Player/Interaction/RadialChoice.cs)

Which of the equal slices of a wheel a direction points at.

**Fields**

```csharp
public const int None = -1
```

**Methods**

```csharp
public static int Pick(Vector2 direction, int count, float firstAngle, float deadZone)
```

- `direction`: From the middle of the wheel, with up positive.
- `firstAngle`: Where the middle of slice 0 is, in degrees clockwise from up. The rest follow clockwise.
- `deadZone`: Shorter directions point at nothing.
