# CatQuarium.Core.Items

[API index](README.md)

## Inventory&lt;T&gt;

```csharp
public class Inventory<T>
```

Source: [Inventory.cs](../../Assets/CatQuarium/Scripts/Core/Items/Inventory.cs)

An ordered, size-limited collection that announces its changes.

**Constructors**

```csharp
public Inventory(int capacity = 0)
```

**Properties**

```csharp
public int Capacity { get; set; }
```

Lowering this below the current count keeps the items but blocks further adds.

```csharp
public IReadOnlyList<T> Items { get; }
```

```csharp
public int Count { get; }
```

```csharp
public bool IsFull { get; }
```

**Events**

```csharp
public event Action Changed
```

**Methods**

```csharp
public virtual bool CanAdd(T item)
```

Whether an item may be added. Override to add rules beyond the item count.

```csharp
public bool TryAdd(T item)
```

Adds an item if `CanAdd` allows it.

```csharp
public void Restore(T item)
```

Puts back an item already held, even over capacity, so that nothing saved is lost.

```csharp
public void RemoveAt(int index)
```

Removes the item at a position in `Items`.

```csharp
protected void Replace(int index, T item)
```

Swaps an item without announcing it; call `NotifyChanged` after the last one.

```csharp
protected void NotifyChanged()
```
