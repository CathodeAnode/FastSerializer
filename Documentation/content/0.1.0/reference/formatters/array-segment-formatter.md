---
title: ArraySegmentFormatter
weight: 60
---

```csharp
public readonly struct ArraySegmentFormatter<T, TFormatter> : IFormatter<ArraySegment<T>>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count followed by the segment's elements via `TFormatter` (no null marker).

- A default segment writes count `0`.
- Negative counts throw `FastSerializerException` on read.
- Reuses the destination segment when its count matches; otherwise allocates a new array-backed segment.
