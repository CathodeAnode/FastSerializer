---
title: Reuse buffers and objects
linkTitle: Memory reuse
weight: 40
---

`FastSerializer` rents one pooled byte buffer and keeps its capacity between calls. `Deserialize` can also fill existing objects and collections. Together these avoid allocations in repeated save and load loops.

## Keep a copy or borrow the buffer

| Call | Result | Lifetime |
| --- | --- | --- |
| `SerializeToArray<T>` | Independent `byte[]` copy | Valid after the serializer is disposed |
| `Serialize<T>` | `ReadOnlySpan<byte>` over the serializer buffer | Until the next write, `Clear` or `Dispose` |
| `Write<T>` / `SerializeStream<T>` | Writes to a stream | `WrittenSpan` describes the last item |

Reuse one `FastSerializer` instance for sequential work. Its buffer is rented on the first write, grows as needed, and returns to the pool on `Dispose`.

```csharp
using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer;

public static class InventorySnapshots
{
    public static byte[] Capture(FastSerializer serializer, List<int> items)
    {
        return serializer.SerializeToArray(items);
    }

    public static void CopyInto(FastSerializer serializer, List<int> items, ref List<int> destination)
    {
        ReadOnlySpan<byte> bytes = serializer.Serialize(items);
        serializer.Deserialize(bytes, ref destination);
    }
}
```

A `FastSerializer` instance isn't thread-safe and can't start a second write while one is already in progress. Use one instance per concurrent operation. See [FastSerializer](../reference/serializer.md) for buffer properties and exception details.

## Fill existing destinations

`Deserialize<T>(bytes)` starts from a default value. Pass an existing destination by `ref` to reuse its memory:

```csharp
serializer.Deserialize(bytes, ref destination);
```

| Type | Reuse behavior |
| --- | --- |
| `[FastSerializable]` class | Overwrites included members on the existing instance; excluded members stay unchanged. |
| `[FastSerializable]` struct | Overwrites included members in place. |
| `T[]`, `ArraySegment<T>`, `Memory<T>` | Reuses backing storage when lengths match; otherwise allocates new storage. `ReadOnlyMemory<T>` is always replaced. |
| `List<T>` | Reuses the list and its capacity (formatted variants also reuse existing items by index). |
| Dictionaries, sets, queues, stacks, linked lists | Clears and refills the existing instance, preserving its comparer. |
| Native containers | Must already be created; see [Native collections](native.md). |

A failed read can leave the destination partially updated. If that matters for live game state, load into a separate object first and swap it in once reading succeeds. See [Errors and diagnostics](../reference/errors.md#runtime-exceptions).
