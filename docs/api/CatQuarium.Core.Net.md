# CatQuarium.Core.Net

[API index](README.md)

## ConnectionMenu

```csharp
public class ConnectionMenu : MonoBehaviour
```

Source: [ConnectionMenu.cs](../../Assets/CatQuarium/Scripts/Core/Net/ConnectionMenu.cs)

Title screen and session selection, shown while this machine is out of game.

**Methods**

```csharp
public void Host(int slot, bool newGame)
```

Starts a server on this machine with a save slot, and joins it.

```csharp
public void Join()
```

Opens Steam Friends in a build, or connects to the local test host in the Editor.

## CoopSO

```csharp
public class CoopSO : ScriptableObject
```

Source: [CoopSO.cs](../../Assets/CatQuarium/Scripts/Core/Net/CoopSO.cs)

Connection settings for co-op play.

**Properties**

```csharp
public ushort Port { get; }
```

```csharp
public string DefaultAddress { get; }
```

## PlayerIdentity

```csharp
public static class PlayerIdentity
```

Source: [PlayerIdentity.cs](../../Assets/CatQuarium/Scripts/Core/Net/PlayerIdentity.cs)

A random id kept on this machine, so a host's save can recognise the player again.

**Properties**

```csharp
public static string Local { get; }
```
