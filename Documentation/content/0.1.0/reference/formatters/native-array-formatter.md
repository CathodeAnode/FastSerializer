---
title: NativeArrayFormatter
weight: 190
---

```csharp
public readonly struct NativeArrayFormatter<T> : IFormatter<NativeArray<T>>
    where T : unmanaged

public readonly struct NativeArrayFormatter<T, TFormatter> : IFormatter<NativeArray<T>>
    where T : unmanaged
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` length followed by elements.

- Requires a created `NativeArray<T>` on both write and read (throws `InvalidOperationException` otherwise).
- Destination `Length` must match the serialized length exactly; the array is never resized (mismatch throws `FastSerializerException`).
- You own allocation and disposal. See [Native collections](../../guides/native.md).
