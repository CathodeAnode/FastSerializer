---
title: ReadOnlyMemoryFormatter
weight: 80
---

```csharp
public readonly struct ReadOnlyMemoryFormatter<T, TFormatter> : IFormatter<ReadOnlyMemory<T>>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count followed by the span's elements via `TFormatter` (no null marker).

- Negative counts throw `FastSerializerException` on read.
- Always allocates a new array-backed `ReadOnlyMemory<T>`; never reuses the destination.
