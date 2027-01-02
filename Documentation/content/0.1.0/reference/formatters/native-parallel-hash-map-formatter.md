---
title: NativeParallelHashMapFormatter
weight: 280
---

```csharp
public readonly struct NativeParallelHashMapFormatter<TKey, TValue, TKeyFormatter, TValueFormatter>
    : IFormatter<NativeParallelHashMap<TKey, TValue>>
    where TKey : unmanaged, IEquatable<TKey>
    where TValue : unmanaged
    where TKeyFormatter : struct, IFormatter<TKey>
    where TValueFormatter : struct, IFormatter<TValue>
```

Writes an `Int32` count followed by formatted key/value pairs.

- Requires a created `NativeParallelHashMap<TKey, TValue>` on both write and read (throws `InvalidOperationException` otherwise).
- Clears and refills the map on read.
- Negative counts or duplicate keys throw `FastSerializerException`.
- You own allocation and disposal. See [Native collections](../../guides/native.md).
