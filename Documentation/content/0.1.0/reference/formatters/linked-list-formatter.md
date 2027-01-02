---
title: LinkedListFormatter
weight: 140
---

```csharp
public readonly struct LinkedListFormatter<T, TFormatter> : IFormatter<LinkedList<T>?>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by elements from first to last.

- Clears and refills an existing list, adding elements in order.
- Counts below `-1` throw `FastSerializerException`.
