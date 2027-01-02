---
title: QueueFormatter
weight: 150
---

```csharp
public readonly struct QueueFormatter<T, TFormatter> : IFormatter<Queue<T>?>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by elements in dequeue order.

- Clears and refills an existing queue, enqueuing elements in order.
- Counts below `-1` throw `FastSerializerException`.
