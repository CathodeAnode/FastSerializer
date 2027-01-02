---
title: NativeBitArrayFormatter
weight: 230
---

```csharp
public readonly struct NativeBitArrayFormatter : IFormatter<NativeBitArray>
```

Writes an `Int32` bit length followed by `(length + 7) / 8` packed bytes (least significant bit first).

- Requires a created `NativeBitArray` on both write and read (throws `InvalidOperationException` otherwise).
- Calls `Resize(length)` on read.
- Negative lengths throw `FastSerializerException`.
- You own allocation and disposal. See [Native collections](../../guides/native.md).
