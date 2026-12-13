# CatQuarium.Shop

[API index](README.md)

## ShopSign

```csharp
public class ShopSign : NetworkBehaviour, IInteractable
```

Source: [ShopSign.cs](../../Assets/CatQuarium/Scripts/Shop/ShopSign.cs)

The sign by the door that says whether the shop is open. Shared by everyone; the host owns it. The shop is open only on the day it was opened and until night falls, and cannot be opened again before morning.

**Properties**

```csharp
public bool IsOpen { get; }
```

Whether the shop is open for business. Meaningful once spawned.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStartClient()
```

```csharp
public string GetPrompt(PlayerInteractor who)
```

```csharp
public void Interact(PlayerInteractor who)
```

```csharp
public void Restore(bool open)
```

Opens or closes the shop for today. It stays closed if asked to open at night. Host only.

```csharp
public static bool IsOpenOn(int openedOn, int today, bool night)
```

Whether a shop opened on one day (0 for not opened) is open now.

**Network calls**

```csharp
[ServerRpc]
public void RequestOpen(bool open)
```

Asks the host to open or close the shop.
