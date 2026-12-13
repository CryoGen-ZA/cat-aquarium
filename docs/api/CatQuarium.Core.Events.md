# CatQuarium.Core.Events

[API index](README.md)

## EventBus

```csharp
public static class EventBus
```

Source: [EventBus.cs](../../Assets/CatQuarium/Scripts/Core/Events/EventBus.cs)

Every event bus, so they can be emptied together.

**Methods**

```csharp
public static void Clear()
```

Drops every subscriber. Runs before each Play session, since statics outlive it without a domain reload.

## EventBus&lt;T&gt;

```csharp
public static class EventBus<T> where T : struct
```

Source: [EventBus.cs](../../Assets/CatQuarium/Scripts/Core/Events/EventBus.cs)

A global channel for one kind of event, identified by its payload type.

Local to this machine: publishing sends nothing over the network. Unsubscribe when the subscriber is disabled.

**Methods**

```csharp
public static void Subscribe(Action<T> handler)
```

```csharp
public static void Unsubscribe(Action<T> handler)
```

```csharp
public static void Publish(T payload)
```
