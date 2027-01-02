---
title: ListFormatter
weight: 90
---

```csharp
public readonly struct ListFormatter<TElement> : IFormatter<List<TElement>?>
    where TElement : unmanaged

public readonly struct ListFormatter<T, TFormatter> : IFormatter<List<T>?>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by elements in index order.

- Counts below `-1` throw `FastSerializerException` on read.
- Reuses the existing list and its capacity.
- The formatted variant also reuses existing items by index for `min(count, oldCount)`, removes extras, and appends the rest.
