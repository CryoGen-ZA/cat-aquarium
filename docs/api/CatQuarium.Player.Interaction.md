# CatQuarium.Player.Interaction

[API index](README.md)

## DialoguePanel

```csharp
public class DialoguePanel : InteractionPanel
```

Source: [DialoguePanel.cs](../../Assets/CatQuarium/Scripts/Player/Interaction/DialoguePanel.cs)

The dialogue box: who is speaking, what they say, and up to three answers lettered A, B and C.

**Properties**

```csharp
protected override string PanelName { get; }
```

**Methods**

```csharp
public void Open(DialogueSO dialogue, IDialogueHost host)
```

Starts a conversation, unless another screen is open.

```csharp
public override void Interact(PlayerInteractor who)
```

Goes on to the next line. A question waits for an answer instead.

```csharp
public override void OnBack()
```

Goes on like the interact button, as leaving part way would skip the events still to come.

```csharp
protected override void OnClosed()
```

## IDialogueHost

```csharp
public interface IDialogueHost
```

Source: [IDialogueHost.cs](../../Assets/CatQuarium/Scripts/Player/Interaction/IDialogueHost.cs)

Whoever a dialogue is held with. It fills in the words that change and acts on the dialogue's events.

**Properties**

```csharp
bool CanTalk { get; }
```

Whether the conversation still makes sense. Read every frame; the dialogue closes when it turns false.

**Methods**

```csharp
string Resolve(string token)
```

What to show for a word written as {token} in the text, or null to leave it as it is.

```csharp
void OnDialogueEvent(string eventName, PlayerInteractor who)
```

Called on the talking player's machine when the dialogue passes an event, after its screen has moved on or closed.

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

A screen opened by interacting with something, and closed by pressing the button again unless overridden.

**Properties**

```csharp
protected PlayerInteractor Interactor { get; }
```

**Methods**

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public virtual void Interact(PlayerInteractor who)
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
