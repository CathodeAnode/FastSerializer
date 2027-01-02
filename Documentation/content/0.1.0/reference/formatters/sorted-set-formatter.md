---
title: SortedSetFormatter
weight: 130
---

```csharp
public readonly struct SortedSetFormatter<T, TFormatter> : IFormatter<SortedSet<T>?>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by elements in comparer order.

- Clears and refills an existing set, preserving its comparer. New sets use the default comparer.
- Counts below `-1` or duplicate elements throw `FastSerializerException`.
