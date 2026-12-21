# CatQuarium.Shop.Computer

[API index](README.md)

## ComputerDesktop

```csharp
public class ComputerDesktop : MonoBehaviour
```

Source: [ComputerDesktop.cs](../../Assets/CatQuarium/Scripts/Shop/Computer/ComputerDesktop.cs)

What the monitor shows: a desktop of apps for the local player using it, and otherwise a screensaver. The panel is drawn to a texture on the monitor, and the mouse is mapped onto it.

**Properties**

```csharp
public Transform Screen { get; }
```

**Methods**

```csharp
public void Open(Camera viewer, PlayerCarrier carrier, PlayerUpgrades upgrades)
```

Shows the desktop to the local player, who sees it through `viewer`.

```csharp
public void Work(StickPointer pointer)
```

Works the desktop with a pointer. Call once a frame while the local player is at the computer.

```csharp
public void ShowIdle(bool inUse)
```

Puts up the screensaver.

```csharp
public void OpenStock()
```

```csharp
public void OpenUpgrades()
```

```csharp
public void OpenBills()
```

```csharp
public void OpenHiring()
```

```csharp
public static Vector2 PanelPoint(Ray ray, Transform screen, Vector2 size)
```

Where a ray meets a monitor, in the pixels of the panel drawn on it.

- `ray`: From the viewer through the mouse.
- `screen`: A unit quad seen from its negative Z side, scaled to the monitor.
- `size`: The panel's width and height in pixels.
- Returns: Not a number if the ray misses.

## ComputerPanel

```csharp
public class ComputerPanel : InteractionPanel
```

Source: [ComputerPanel.cs](../../Assets/CatQuarium/Scripts/Shop/Computer/ComputerPanel.cs)

The local player sitting at the computer: the camera moves up to the monitor and the cursor works its desktop. A gamepad moves a pointer with the left stick and clicks with the south button.

**Properties**

```csharp
protected override string PanelName { get; }
```

```csharp
protected override VisualElement Scrolled { get; }
```

**Methods**

```csharp
public bool TryUse(ComputerTerminal terminal)
```

Starts using a terminal, unless another screen is open.

```csharp
public void Leave()
```

Stops using the computer.

```csharp
protected override void OnClosed()
```

## ComputerTerminal

```csharp
public class ComputerTerminal : NetworkBehaviour, IInteractable
```

Source: [ComputerTerminal.cs](../../Assets/CatQuarium/Scripts/Shop/Computer/ComputerTerminal.cs)

The backroom computer. One player uses it at a time; the host decides who.

**Properties**

```csharp
public ComputerDesktop Desktop { get; }
```

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public override void OnStopClient()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

**Network calls**

```csharp
[ServerRpc]
public void RequestRelease(NetworkConnection sender = null)
```

Gives up the computer, if this player is using it.

```csharp
[ServerRpc]
private void ServerUse(NetworkObject player, NetworkConnection sender = null)
```
