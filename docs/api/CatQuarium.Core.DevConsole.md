# CatQuarium.Core.DevConsole

[API index](README.md)

## CommandException

```csharp
public class CommandException : Exception
```

Source: [CommandException.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/CommandException.cs)

Thrown by a console command that can't do what was asked; the message is shown to the user.

**Constructors**

```csharp
public CommandException(string message)
```

## CommandRegistry

```csharp
public sealed class CommandRegistry
```

Source: [CommandRegistry.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/CommandRegistry.cs)

Holds the console commands and runs typed lines against them.

**Properties**

```csharp
public IReadOnlyList<ConsoleCommand> Commands { get; }
```

Commands sorted by name.

**Methods**

```csharp
public void DiscoverIn(IEnumerable<Assembly> assemblies)
```

Adds every `ConsoleCommandAttribute` method in this module and in the assemblies that reference it. Test assemblies are skipped.

```csharp
public void Add(string name, string help, MethodInfo method)
```

Registers a command. A method that can't be one is reported and ignored.

- `name`: What is typed to run it; may be several words.
- `help`: One line description.
- `method`: Static method to call.

```csharp
public CommandResult Execute(string line)
```

Runs a typed line: a command name followed by its arguments, separated by spaces.

```csharp
public Completion Complete(string line)
```

Completes a partly typed command name. Each typed word has to start the word at the same place in the name, ignoring case. A single match is filled in; several extend the line to what their names share.

- `line`: The input line so far; arguments are not completed.

## CommandResult

```csharp
public readonly struct CommandResult
```

Source: [CommandResult.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/CommandResult.cs)

Outcome of running a console line.

**Properties**

```csharp
public bool Succeeded { get; }
```

```csharp
public string Message { get; }
```

Text to show; may be empty.

**Methods**

```csharp
public static CommandResult Success(string message)
```

```csharp
public static CommandResult Failure(string message)
```

## Completion

```csharp
public readonly struct Completion
```

Source: [Completion.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/Completion.cs)

Result of completing a partly typed command name.

**Properties**

```csharp
public string Line { get; }
```

What the input line should now read.

```csharp
public IReadOnlyList<ConsoleCommand> Matches { get; }
```

The commands the typed text could mean, sorted by name.

## ConsoleCommand

```csharp
public sealed class ConsoleCommand
```

Source: [ConsoleCommand.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/ConsoleCommand.cs)

A registered console command.

**Properties**

```csharp
public string Name { get; }
```

```csharp
public string Help { get; }
```

```csharp
public string Usage { get; }
```

The name followed by its arguments: &lt;required&gt; and [optional].

## ConsoleCommandAttribute

```csharp
public sealed class ConsoleCommandAttribute : PreserveAttribute
```

Source: [ConsoleCommandAttribute.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/ConsoleCommandAttribute.cs)

Makes a static method a developer console command; it is found automatically. Its parameters become the command's arguments (string, int, float, bool, enum; nullable or with a default value to be optional), and a returned string is printed. Throw `CommandException` to report a failure.

Derives from `PreserveAttribute` because nothing else references command methods.

**Constructors**

```csharp
public ConsoleCommandAttribute(string name, string help)
```

**Properties**

```csharp
public string Name { get; }
```

What is typed to run it; may be several words. Case doesn't matter.

```csharp
public string Help { get; }
```

One line shown by the Help command.

## DevConsole

```csharp
public static partial class DevConsole
```

Source: [DevConsole.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/DevConsole.cs)

The developer console: runs commands and tracks whether its window is open. Only exists in the editor and development builds.

Static state per client process, reset on every play session. Nothing is networked.

**Properties**

```csharp
public static bool IsAvailable { get; }
```

False in release builds, where the window is never created and nothing runs.

```csharp
public static bool IsOpen { get; }
```

```csharp
public static CommandRegistry Registry { get; }
```

The commands, discovered on first use.

**Events**

```csharp
public static event Action<bool> OpenChanged
```

Raised when the window opens (true) or closes (false). Subscribe from BeforeSceneLoad or later.

**Methods**

```csharp
public static void SetOpen(bool open)
```

```csharp
public static CommandResult Execute(string line)
```

## DevConsoleSettingsSO

```csharp
public class DevConsoleSettingsSO : ScriptableObject
```

Source: [DevConsoleSettingsSO.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/DevConsoleSettingsSO.cs)

Setup of the developer console window. One asset named `ResourceName` in a Resources folder.

**Fields**

```csharp
public const string ResourceName = "DevConsoleSettings"
```

**Properties**

```csharp
public string ToggleBinding { get; }
```

```csharp
public int MaxLogLines { get; }
```

```csharp
public int HistoryLength { get; }
```

```csharp
public int FpsSampleFrames { get; }
```

```csharp
public float FpsRefreshSeconds { get; }
```

```csharp
public PanelSettings PanelSettings { get; }
```

```csharp
public StyleSheet StyleSheet { get; }
```

## FrameStats

```csharp
public sealed class FrameStats
```

Source: [FrameStats.cs](../../Assets/CatQuarium/Scripts/Core/DevConsole/FrameStats.cs)

Rolling record of the most recent frame times, for the average and the 1% low frame rate.

**Constructors**

```csharp
public FrameStats(int capacity)
```

How many of the most recent frames are kept.

**Properties**

```csharp
public int Count { get; }
```

How many frames are recorded now.

```csharp
public float AverageFps { get; }
```

Frames per second over all recorded frames; zero when there are none.

```csharp
public float OnePercentLowFps { get; }
```

Frames per second over the slowest 1% of the recorded frames (at least one frame); zero when there are none.

**Methods**

```csharp
public void Add(float seconds)
```

Records one frame's duration in seconds, replacing the oldest once full.

```csharp
public void Clear()
```

Forgets every recorded frame.
