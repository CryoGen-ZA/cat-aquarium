# CatQuarium.Environment.Day

[API index](README.md)

## DayCycle

```csharp
public class DayCycle : NetworkBehaviour
```

Source: [DayCycle.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayCycle.cs)

The shared clock. The host runs it; every machine announces what it reaches on its own event bus.

**Properties**

```csharp
public int Day { get; }
```

The day number, starting at 1, or 0 until the time is known.

```csharp
public DayPhase Phase { get; }
```

```csharp
public DaySO Config { get; }
```

```csharp
public float Length { get; }
```

Seconds from the start of morning until the clock stops.

```csharp
public bool IsNight { get; }
```

Whether the clock has reached night. Right as soon as the clock is set, unlike `Phase`.

```csharp
public float Position { get; }
```

Where the time now falls along the day, from 0 to 1.

```csharp
public (int day, float elapsed) Clock { get; }
```

The day number and seconds into it that every machine is shown.

**Events**

```csharp
public event Action Ending
```

Raised on the host as a day is ended, while the clock still shows it.

**Methods**

```csharp
public override void OnStartServer()
```

```csharp
public override void OnStopNetwork()
```

```csharp
public void Restore(int day, float elapsed)
```

Sets the clock to a saved time. Host only.

```csharp
public float PositionOf(DayPhase phase, float at)
```

Where a point in a part of the day falls along it, from 0 to 1.

**Network calls**

```csharp
[ServerRpc]
public void RequestEndDay()
```

Asks the host to start the next day. Refused unless it is night.

## DayEventReached

```csharp
public readonly struct DayEventReached
```

Source: [DayEvents.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayEvents.cs)

A time listed in the day config was reached.

**Constructors**

```csharp
public DayEventReached(int day, DayPhase phase, string name)
```

**Properties**

```csharp
public int Day { get; }
```

```csharp
public DayPhase Phase { get; }
```

```csharp
public string Name { get; }
```

## DayLighting

```csharp
public class DayLighting : MonoBehaviour
```

Source: [DayLighting.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayLighting.cs)

Moves the sun and the moon, and sets the sky and ambient light to match the time of day.

Only one of sun and moon is on at a time: only the scene's main light casts shadows, and a moon without them would shine through the roofs.

**Properties**

```csharp
public CloudStyle CloudStyle { get; set; }
```

How the clouds are drawn. Starts as the sky config's style.

**Methods**

```csharp
public static float SunFade(float sunPitch)
```

How much of the sun's strength is left at a height above the horizon, from 0 to 1.

```csharp
public static float MoonRise(float sunPitch, float lowestSunPitch)
```

How far the moon has climbed, from 0 to 1. It starts as the sun reaches the horizon.

- `sunPitch`: Degrees the sun is above the horizon.
- `lowestSunPitch`: Where the sun ends the day, below the horizon.

```csharp
public void Apply(float progress)
```

Lights the scene for a point in the day, from 0 to 1.

```csharp
public void ApplyLights(float progress)
```

Sets the sun, moon and ambient light only, as the lighting bake needs outside Play.

## DayPhase

```csharp
public enum DayPhase
```

Source: [DayPhase.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayPhase.cs)

The parts of a day, in order.

**Values**

```csharp
Morning
```

```csharp
Afternoon
```

```csharp
Night
```

## DayPhaseChanged

```csharp
public readonly struct DayPhaseChanged
```

Source: [DayEvents.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayEvents.cs)

A part of the day began, or was already under way when this machine joined. Morning with a higher day number means the day was ended.

**Constructors**

```csharp
public DayPhaseChanged(int day, DayPhase phase)
```

**Properties**

```csharp
public int Day { get; }
```

```csharp
public DayPhase Phase { get; }
```

## DaySO

```csharp
public class DaySO : ScriptableObject
```

Source: [DaySO.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DaySO.cs)

How long a day lasts, what happens during it and how it is lit. Lighting runs from 0 to 1 over the day: morning is the first third, afternoon the second, night the last.

**Properties**

```csharp
public IReadOnlyList<DayTimedEvent> Events { get; }
```

```csharp
public float SunriseYaw { get; }
```

```csharp
public float SunsetYaw { get; }
```

```csharp
public AnimationCurve SunPitch { get; }
```

```csharp
public Gradient SunColour { get; }
```

```csharp
public AnimationCurve SunIntensity { get; }
```

```csharp
public AnimationCurve AmbientBrightness { get; }
```

```csharp
public Color MoonColour { get; }
```

```csharp
public float MoonIntensity { get; }
```

```csharp
public float MoonHeight { get; }
```

```csharp
public float MoonYaw { get; }
```

**Methods**

```csharp
public DayTimeline CreateTimeline()
```

```csharp
public Sprite IconFor(DayPhase phase)
```

## DayTimedEvent

```csharp
public struct DayTimedEvent
```

Source: [DayTimedEvent.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayTimedEvent.cs)

A named moment in the day.

**Constructors**

```csharp
public DayTimedEvent(string name, DayPhase phase, float at, Sprite icon = null)
```

**Properties**

```csharp
public string Name { get; }
```

```csharp
public DayPhase Phase { get; }
```

```csharp
public float At { get; }
```

```csharp
public Sprite Icon { get; }
```

## DayTimeline

```csharp
public class DayTimeline
```

Source: [DayTimeline.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayTimeline.cs)

Turns the time since morning into parts of the day, and announces on the event bus what has been reached.

**Constructors**

```csharp
public DayTimeline(float morning, float afternoon, float night, IReadOnlyList<DayTimedEvent> events)
```

**Properties**

```csharp
public float Length { get; }
```

Seconds from the start of morning until night stops advancing.

```csharp
public int Day { get; }
```

The day last observed, or 0 before any.

```csharp
public DayPhase Phase { get; }
```

The part of the day last observed.

**Methods**

```csharp
public DayPhase PhaseAt(float elapsed)
```

```csharp
public float PositionAt(float elapsed)
```

Where a time falls along the day as it is played, from 0 to 1.

```csharp
public float PositionOf(DayPhase phase, float at)
```

Where a point in a part of the day falls along it, from 0 to 1.

```csharp
public float ProgressAt(float elapsed)
```

How far through the whole day a time is, from 0 to 1, giving each part an equal third whatever its length.

```csharp
public float ElapsedAt(float progress)
```

The time at which `ProgressAt` gives a progress from 0 to 1; the same mapping the other way.

```csharp
public void Observe(int day, float elapsed)
```

Publishes everything reached since the last observation.

A first observation part way through a day announces only the current part, not what has passed.

```csharp
public void Reset()
```

Forgets what was observed, as when leaving a session.

## DayTimelineHud

```csharp
public class DayTimelineHud : MonoBehaviour
```

Source: [DayTimelineHud.cs](../../Assets/CatQuarium/Scripts/Environment/Day/DayTimelineHud.cs)

The bar showing the whole day: its parts, the icons of events that have one, and a marker for the time now.

## EndDayButton

```csharp
public class EndDayButton : MonoBehaviour
```

Source: [EndDayButton.cs](../../Assets/CatQuarium/Scripts/Environment/Day/EndDayButton.cs)

The button that ends the day, usable only at night.

**Methods**

```csharp
public void Refresh()
```

Matches the button to the time now, for a player who joined after the last change.

## LightingScenarios

```csharp
public static class LightingScenarios
```

Source: [LightingScenarios.cs](../../Assets/CatQuarium/Scripts/Environment/Day/LightingScenarios.cs)

The times of day the bounce light is baked for, and how the game blends between them.

**Fields**

```csharp
public static readonly (string Name, float Progress)[] All
```

Name and point in the day, from 0 to 1, of each bake, in order.

**Methods**

```csharp
public static (string From, string To, float Blend) At(float progress)
```

The two bakes either side of a point in the day, and how far it is from the first to the second.
