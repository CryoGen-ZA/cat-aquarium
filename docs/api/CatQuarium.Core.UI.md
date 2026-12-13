# CatQuarium.Core.UI

[API index](README.md)

## DocumentLabel

```csharp
public class DocumentLabel : MonoBehaviour
```

Source: [DocumentLabel.cs](../../Assets/CatQuarium/Scripts/Core/UI/DocumentLabel.cs)

The text of one label in a document. Kept here because a document rebuilds its elements each time it is enabled, and has none to write to while disabled.

**Properties**

```csharp
public string Text { get; set; }
```

## ListRow

```csharp
public class ListRow
```

Source: [ListRow.cs](../../Assets/CatQuarium/Scripts/Core/UI/ListRow.cs)

One line in a list, usually with a button that acts on it.

**Constructors**

```csharp
public ListRow(string buttonCaption, Action<int> clicked)
```

Creates an empty line.

- `buttonCaption`: Text on the button, or null for a line without one.
- `clicked`: Called with the line's index when the button is used.

**Properties**

```csharp
public VisualElement Element { get; }
```

```csharp
public Button Button { get; }
```

**Methods**

```csharp
public void Show(string text, int index, string refusal, Sprite icon = null)
```

Displays a line.

- `text`: What the line is about.
- `index`: Passed back when the button is clicked.
- `refusal`: Why the button cannot be used, or null if it can.
- `icon`: A picture to go before the text, or null for none.

## PieSlice

```csharp
public partial class PieSlice : VisualElement
```

Source: [PieSlice.cs](../../Assets/CatQuarium/Scripts/Core/UI/PieSlice.cs)

A slice of a ring, filling its element and drawn in its text colour. Angles are in degrees clockwise from the right.

**Constructors**

```csharp
public PieSlice()
```

**Properties**

```csharp
public float StartAngle { get; set; }
```

```csharp
public float Sweep { get; set; }
```

## PriceRow

```csharp
public class PriceRow
```

Source: [PriceRow.cs](../../Assets/CatQuarium/Scripts/Core/UI/PriceRow.cs)

A name, an amount and buttons that step it up and down.

**Constructors**

```csharp
public PriceRow()
```

**Properties**

```csharp
public VisualElement Element { get; }
```

**Events**

```csharp
public event Action<int> Stepped
```

Raised with the size of the step wanted, negative to lower.

**Methods**

```csharp
public void Show(string name, string amount)
```

```csharp
public void Focus()
```

Puts a gamepad or keyboard on the row.

## PriceTag

```csharp
public class PriceTag : MonoBehaviour
```

Source: [PriceTag.cs](../../Assets/CatQuarium/Scripts/Core/UI/PriceTag.cs)

A small board in the world with one line of text. Hidden until it has something to say.

**Methods**

```csharp
public void Show(string text)
```

Writes on the tag and shows it.

```csharp
public void Hide()
```

Takes the tag out of sight.

## RowList

```csharp
public class RowList
```

Source: [RowList.cs](../../Assets/CatQuarium/Scripts/Core/UI/RowList.cs)

A scrolling list of rows. Fill it with `Begin`, `Add` and `End`.

**Constructors**

```csharp
public RowList(VisualElement parent, string buttonCaption, string emptyText)
```

A null button caption makes a list of plain lines, which cannot be selected.

**Properties**

```csharp
public int Count { get; }
```

Number of rows shown.

**Events**

```csharp
public event Action<int> Clicked
```

Raised with the position of the row whose button was used.

**Methods**

```csharp
public void Begin()
```

```csharp
public void Add(string text, string refusal = null, Sprite icon = null)
```

Adds a row. A refusal stops its button working and is shown beside the text.

```csharp
public void End()
```

```csharp
public void Select(int index)
```

Focuses a button at or near a position, so a gamepad or keyboard can work the list.
