---
title: FixedListFormatter
weight: 180
---

```csharp
public readonly struct FixedListFormatter<TList, TElement> : IFormatter<TList>
    where TList : unmanaged, INativeList<TElement>
    where TElement : unmanaged

public readonly struct FixedListFormatter<TList, T, TFormatter> : IFormatter<TList>
    where TList : unmanaged, INativeList<T>
    where T : unmanaged
    where TFormatter : struct, IFormatter<T>
```

Handles Unity `FixedList*` and `FixedString*` types (where `TElement` is `byte` for fixed strings).

- Inline storage: requires no allocation or disposal, and can be used as elements inside other collections.
- Writes an `Int32` count followed by elements. Capacity is not encoded, so any destination that fits the serialized count works.
- Counts below `0` or above destination `Capacity` throw `FastSerializerException`.
