---
title: NativeQueueFormatter
weight: 240
---

```csharp
public readonly struct NativeQueueFormatter<T, TFormatter> : IFormatter<NativeQueue<T>>
    where T : unmanaged
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count followed by elements in dequeue order via `TFormatter`.

- Requires a created `NativeQueue<T>` on both write and read (throws `InvalidOperationException` otherwise).
- Clears and refills the queue on read.
- Negative counts throw `FastSerializerException`.
- You own allocation and disposal. See [Native collections](../../guides/native.md).
