# CatQuarium.Core.Dialogue

[API index](README.md)

## DialogueCharacterSO

```csharp
public class DialogueCharacterSO : ScriptableObject
```

Source: [DialogueCharacterSO.cs](../../Assets/CatQuarium/Scripts/Core/Dialogue/DialogueCharacterSO.cs)

Someone who speaks in dialogues: their name, role and artwork.

**Properties**

```csharp
public string DisplayName { get; }
```

```csharp
public string Role { get; }
```

```csharp
public Sprite Portrait { get; }
```

```csharp
public string Title { get; }
```

The name and role as shown on the dialogue box.

## DialogueChoice

```csharp
public struct DialogueChoice
```

Source: [DialogueStep.cs](../../Assets/CatQuarium/Scripts/Core/Dialogue/DialogueStep.cs)

One thing the player can answer, and where that leads.

**Fields**

```csharp
public string Text
```

```csharp
public int Next
```

Position of the step this leads to, or `DialogueSO.End`.

## DialogueSO

```csharp
public class DialogueSO : ScriptableObject
```

Source: [DialogueSO.cs](../../Assets/CatQuarium/Scripts/Core/Dialogue/DialogueSO.cs)

A conversation, built from a dialogue graph file when Unity imports it. Edit the graph, not this.

**Fields**

```csharp
public const int End = -1
```

In place of a step's position: the conversation is over.

```csharp
public const int MaxChoices = 3
```

**Properties**

```csharp
public int Start { get; }
```

```csharp
public IReadOnlyList<DialogueStep> Steps { get; }
```

**Methods**

```csharp
public static DialogueSO Create(int start, params DialogueStep[] steps)
```

## DialogueSession

```csharp
public class DialogueSession
```

Source: [DialogueSession.cs](../../Assets/CatQuarium/Scripts/Core/Dialogue/DialogueSession.cs)

One run through a dialogue: which line is being said, and the events passed on the way to it.

**Constructors**

```csharp
public DialogueSession(DialogueSO dialogue)
```

**Properties**

```csharp
public DialogueStep Line { get; }
```

The line being said, or null once the conversation is over.

```csharp
public IReadOnlyList<string> Events { get; }
```

The events passed by the last move, in order. The next move replaces them.

```csharp
public bool HasChoices { get; }
```

**Methods**

```csharp
public bool Advance()
```

Goes on to the next line. Does nothing while a choice is waiting to be made.

```csharp
public bool Choose(int choice)
```

Answers with a choice by position. Does nothing if there is no such choice.

## DialogueStep

```csharp
public class DialogueStep
```

Source: [DialogueStep.cs](../../Assets/CatQuarium/Scripts/Core/Dialogue/DialogueStep.cs)

One step of a dialogue: a line someone says, or an event sent to the game.

**Properties**

```csharp
public DialogueCharacterSO Speaker { get; }
```

```csharp
public string Text { get; }
```

```csharp
public string EventName { get; }
```

```csharp
public DialogueChoice[] Choices { get; }
```

```csharp
public int Next { get; }
```

The step after this one when there are no choices, or `DialogueSO.End`.

```csharp
public bool IsEvent { get; }
```

**Methods**

```csharp
public static DialogueStep Line(DialogueCharacterSO speaker, string text, int next, params DialogueChoice[] choices)
```

```csharp
public static DialogueStep Event(string eventName, int next)
```
