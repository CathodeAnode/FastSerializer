---
title: NativeSliceFormatter
weight: 210
---

```csharp
public readonly struct NativeSliceFormatter<T, TFormatter> : IFormatter<NativeSlice<T>>
    where T : unmanaged
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` length followed by elements formatted via `TFormatter`.

- Requires a created slice (`Stride != 0`).
- Destination `Length` must match the serialized length exactly (mismatch throws `FastSerializerException`).
- Preserves stride and elements outside the slice.
- Keep the backing array alive while using the slice. See [Native collections](../../guides/native.md).
