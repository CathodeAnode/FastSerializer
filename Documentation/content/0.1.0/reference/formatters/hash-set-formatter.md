---
title: HashSetFormatter
weight: 120
---

```csharp
public readonly struct HashSetFormatter<T, TFormatter> : IFormatter<HashSet<T>?>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by elements in enumeration order.

- Clears and refills an existing set (ensuring capacity), preserving its comparer. New sets use the default comparer.
- Counts below `-1` or duplicate elements throw `FastSerializerException`.
