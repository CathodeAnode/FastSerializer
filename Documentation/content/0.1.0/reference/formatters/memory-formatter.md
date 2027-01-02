---
title: MemoryFormatter
weight: 70
---

```csharp
public readonly struct MemoryFormatter<T, TFormatter> : IFormatter<Memory<T>>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count followed by the span's elements via `TFormatter` (no null marker).

- Negative counts throw `FastSerializerException` on read.
- Reuses the destination `Memory<T>` when its length matches; otherwise allocates a new array-backed `Memory<T>`.
