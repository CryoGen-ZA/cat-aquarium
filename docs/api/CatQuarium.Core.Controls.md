# CatQuarium.Core.Controls

[API index](README.md)

## ActiveDevice

```csharp
public static partial class ActiveDevice
```

Source: [ActiveDevice.cs](../../Assets/CatQuarium/Scripts/Core/Controls/ActiveDevice.cs)

Whether the player last used a gamepad or the keyboard and mouse.

**Properties**

```csharp
public static Gamepad Pad { get; }
```

The gamepad in use, or null while the keyboard and mouse are.

```csharp
public static bool IsGamepad { get; }
```

**Events**

```csharp
public static event Action Changed
```

Raised when the player picks up a different device.

## ControlNames

```csharp
public static class ControlNames
```

Source: [ControlNames.cs](../../Assets/CatQuarium/Scripts/Core/Controls/ControlNames.cs)

Names the keys and buttons in prompts. Write {Interact}: talk and it reads "E: talk" on a keyboard, "Y: talk" on an Xbox controller and "Triangle: talk" on a PlayStation one. A token in lower case, for the middle of a sentence, gives "left click" rather than "Left click".

**Properties**

```csharp
public static IEnumerable<string> Tokens { get; }
```

**Methods**

```csharp
public static string Fill(string text, Gamepad pad)
```

Replaces the tokens with names for a gamepad, or for the keyboard and mouse if it is null.
