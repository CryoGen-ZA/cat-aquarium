# CatQuarium.Environment.Audio

[API index](README.md)

## Music

```csharp
public static partial class Music
```

Source: [Music.cs](../../Assets/CatQuarium/Scripts/Environment/Audio/Music.cs)

Plays the game's music from anywhere. One track at a time, heard only on this machine.

**Properties**

```csharp
public static MusicSO Current { get; }
```

The track playing or fading in, or null when there is none.

**Methods**

```csharp
public static void Play(MusicSO track)
```

Fades the track in, crossfading from any other. Does nothing if it is already playing.

```csharp
public static void Stop()
```

Fades out whatever is playing.

## MusicSO

```csharp
public class MusicSO : ScriptableObject
```

Source: [MusicSO.cs](../../Assets/CatQuarium/Scripts/Environment/Audio/MusicSO.cs)

A piece of music and how to play it, passed to `Music.Play`.

**Properties**

```csharp
public AudioClip Clip { get; }
```

The audio to play.

```csharp
public float Volume { get; }
```

Loudness once faded in, from 0 to 1.

```csharp
public float Pitch { get; }
```

Playback speed and pitch, where 1 is as recorded.

```csharp
public bool Loop { get; }
```

Whether it starts again when it ends.

```csharp
public float FadeSeconds { get; }
```

How long fades take, in seconds.
