# CatQuarium.Player.Menu

[API index](README.md)

## PlayerMenuPanel

```csharp
public class PlayerMenuPanel : TabbedMenu
```

Source: [PlayerMenuPanel.cs](../../Assets/CatQuarium/Scripts/Player/Menu/PlayerMenuPanel.cs)

The player's own screen: what they are carrying, how the shop is doing, and their Fishdex.

**Properties**

```csharp
protected override string PanelName { get; }
```

```csharp
protected override string TabViewName { get; }
```

```csharp
protected override int TabCount { get; }
```

```csharp
protected override int OpeningTab { get; }
```

**Methods**

```csharp
protected override void OnEnable()
```

```csharp
protected override void OnDisable()
```

```csharp
protected override void OnClosed()
```

```csharp
protected override void SetUpTabs(TabView tabs)
```

```csharp
protected override void OnOpened()
```

```csharp
protected override void OnTabShown(int tab)
```
