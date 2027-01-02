---
title: NativeParallelHashSetFormatter
weight: 260
---

```csharp
public readonly struct NativeParallelHashSetFormatter<T, TFormatter> : IFormatter<NativeParallelHashSet<T>>
    where T : unmanaged, IEquatable<T>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count followed by elements formatted via `TFormatter`.

- Requires a created `NativeParallelHashSet<T>` on both write and read (throws `InvalidOperationException` otherwise).
- Clears and refills the set on read.
- Negative counts or duplicate elements throw `FastSerializerException`.
- You own allocation and disposal. See [Native collections](../../guides/native.md).
