---
title: NativeListFormatter
weight: 200
---

```csharp
public readonly struct NativeListFormatter<TElement> : IFormatter<NativeList<TElement>>
    where TElement : unmanaged

public readonly struct NativeListFormatter<T, TFormatter> : IFormatter<NativeList<T>>
    where T : unmanaged
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count followed by elements.

- Requires a created `NativeList<T>` on both write and read (throws `InvalidOperationException` otherwise).
- Raw variant calls `ResizeUninitialized(count)`.
- Formatted variant reuses existing items by index and grows as needed.
- Negative counts throw `FastSerializerException`.
- You own allocation and disposal. See [Native collections](../../guides/native.md).
