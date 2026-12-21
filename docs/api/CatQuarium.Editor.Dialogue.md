# CatQuarium.Editor.Dialogue

[API index](README.md)

## DialogueCompiler

```csharp
public class DialogueCompiler
```

Source: [DialogueCompiler.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueCompiler.cs)

Checks a dialogue graph and turns it into the steps the game runs.

**Constructors**

```csharp
public DialogueCompiler(Graph graph)
```

**Properties**

```csharp
public IReadOnlyList<DialogueProblem> Problems { get; }
```

```csharp
public bool HasErrors { get; }
```

**Methods**

```csharp
public DialogueSO Build()
```

Builds the dialogue. Only call this when there are no errors.

## DialogueGraph

```csharp
public class DialogueGraph : Graph
```

Source: [DialogueGraph.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueGraph.cs)

The graph a dialogue is written in. Saving one builds the `Core.Dialogue.DialogueSO` the game reads.

**Fields**

```csharp
public const string Extension = "dialogue"
```

**Methods**

```csharp
public override void OnGraphChanged(GraphLogger graphLogger)
```

## DialogueImporter

```csharp
public class DialogueImporter : ScriptedImporter
```

Source: [DialogueImporter.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueImporter.cs)

Builds a dialogue graph file into the `DialogueSO` the game reads, as the file's main asset.

**Methods**

```csharp
public override void OnImportAsset(AssetImportContext context)
```

## DialogueNode

```csharp
public abstract class DialogueNode : Node
```

Source: [DialogueNodes.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueNodes.cs)

A node that can be reached from another one.

**Fields**

```csharp
public const string In = "in"
```

```csharp
public const string Next = "next"
```

**Methods**

```csharp
protected T Read<T>(string option)
```

```csharp
protected static void AddIn(IPortDefinitionContext context)
```

```csharp
protected static void AddOut(IPortDefinitionContext context, string name, string label)
```

## DialogueProblem

```csharp
public readonly struct DialogueProblem
```

Source: [DialogueCompiler.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueCompiler.cs)

Something wrong with a dialogue graph, and the node it is about, if any.

**Fields**

```csharp
public readonly string Message
```

```csharp
public readonly DialogueNode Node
```

```csharp
public readonly bool IsError
```

Errors stop the dialogue being built; the rest are warnings.

**Constructors**

```csharp
public DialogueProblem(string message, DialogueNode node, bool isError)
```

## EventNode

```csharp
public class EventNode : DialogueNode
```

Source: [DialogueNodes.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueNodes.cs)

Tells the character's script that the conversation got here, by name.

**Fields**

```csharp
public const string NameOption = "event"
```

**Properties**

```csharp
public string EventName { get; }
```

**Methods**

```csharp
protected override void OnDefineOptions(IOptionDefinitionContext context)
```

```csharp
protected override void OnDefinePorts(IPortDefinitionContext context)
```

## LineNode

```csharp
public class LineNode : DialogueNode
```

Source: [DialogueNodes.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueNodes.cs)

Something a character says, with up to three answers for the player. Each filled-in answer gets its own output.

**Fields**

```csharp
public const string SpeakerOption = "speaker"
```

```csharp
public const string TextOption = "text"
```

**Properties**

```csharp
public DialogueCharacterSO Speaker { get; }
```

```csharp
public string Text { get; }
```

**Methods**

```csharp
public static string Letter(int choice)
```

The answers' options and outputs are named by their letters.

```csharp
public string Choice(int choice)
```

```csharp
protected override void OnDefineOptions(IOptionDefinitionContext context)
```

```csharp
protected override void OnDefinePorts(IPortDefinitionContext context)
```

## StartNode

```csharp
public class StartNode : DialogueNode
```

Source: [DialogueNodes.cs](../../Assets/CatQuarium/Scripts/Editor/Dialogue/DialogueNodes.cs)

Where the conversation begins. A graph has exactly one.

**Methods**

```csharp
protected override void OnDefinePorts(IPortDefinitionContext context)
```
