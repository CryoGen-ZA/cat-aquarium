# Developer console

Press `` ` `` in the editor or a development build. `Help` lists the commands, Up/Down walk the history and Esc
closes. Release builds never create it.

Tab completes command names and shows the matching ones with their arguments. The start of each word is enough
(`t sc` finds `Time Scale`). Arguments are not completed.

## Adding a command

Reference this assembly (`CatQuarium` already does) and mark a static method. Nothing else needs editing.

```csharp
[ConsoleCommand("Give Fuel", "Fills the tank.")]
private static string GiveFuel(float litres, bool silent = false)
{
    if (litres <= 0f) throw new CommandException("Litres must be above zero.");
    return silent ? string.Empty : $"Added {litres} l.";
}
```

- The name may be several words and is not case sensitive; the longest matching name wins.
- Parameters become space separated arguments: `string`, `int`, `float`, `bool` (`on`/`off` too) and enums. A default
  value or a nullable type makes one optional.
- A returned string is printed. Throw `CommandException` to report a failure.
- This module must not reference game code. Game commands live with the game (`CatQuarium/Scripts/Core/DevCommands/`).

`FPS` toggles a frame rate counter (current, average and 1% low) in the top right corner.

`Resources/DevConsoleSettings` holds the toggle binding, log and history length, the FPS counter's sample count and
refresh rate, and the window assets.

The code is in `Scripts/Core/DevConsole/`, with its tests in `Tests/Editor/` there.
