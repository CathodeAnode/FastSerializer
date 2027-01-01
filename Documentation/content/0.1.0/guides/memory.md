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
| `Serialize<T>` | `ReadOnlySpan<byte>` over the serializer buffer | Until the next write, `Clear` or disposal |
| `Write<T>` / `SerializeStream<T>` | Writes to a stream | `WrittenSpan` describes the last item after success |

```csharp
using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer;

public static class InventorySnapshots
{
    public static byte[] Capture(List<int> items)
    {
        using FastSerializer serializer = new FastSerializer();
        return serializer.SerializeToArray(items);
    }

    public static void CopyInto(FastSerializer serializer, List<int> items, ref List<int> destination)
    {
        ReadOnlySpan<byte> bytes = serializer.Serialize(items);
        serializer.Deserialize(bytes, ref destination);
    }
}
```

Reuse one serializer for sequential operations. It rents storage on the first write, so `Capacity` is `0` before then, grows as needed, and keeps capacity until `Dispose`. Each `Serialize` replaces the previous content and resets `WrittenCount` before writing; it publishes the new count only after serialization succeeds. `Clear` resets `WrittenCount` without releasing capacity. `Dispose` returns the rented array to the pool; repeated disposal is safe.

Only one write may run at a time. Nested `Serialize`, `Write`, `SerializeStream`, `Clear` or `Dispose` on the same instance during a write, including stream callbacks and `IEnumerable<T>` enumeration, throws `InvalidOperationException`. Use separate instances for concurrent operations.

## Fill existing destinations

`Deserialize<T>(ReadOnlySpan<byte> source)` starts from a default destination. To reuse an object or collection, use the overload with a `ref` destination:

```csharp
serializer.Deserialize(bytes, ref destination);
```

The formatter updates the existing destination where its representation allows it:

| Type | Reuse behavior |
| --- | --- |
| `[FastSerializable]` class | Reuses the existing instance when present and overwrites included members. A `false` presence flag sets the reference to `null`. Excluded members on a reused instance remain unchanged. |
| `[FastSerializable]` struct | Overwrites included members in place. |
| `T[]` | Reuses the array only when its length matches the saved count; otherwise assigns a new exact-length array. |
| `List<T>` raw | Reuses the list and its capacity; count `-1` sets the reference to `null`. |
| `List<T>` formatted | Reuses the list, offers existing items to the element formatter by index, removes extra items and appends new items. Count `-1` sets the reference to `null`. |
| `ArraySegment<T>`, `Memory<T>` | Reuse the existing backing storage when the length matches; otherwise assign new array-backed storage. `ReadOnlyMemory<T>` is always replaced. |
| Dictionaries, sets, queues, stacks and linked lists | Clear the existing instance and refill it, preserving its comparer where applicable. Count `-1` sets the reference to `null`. |
| Native containers | Require created storage and follow container-specific rules; see [Native collections](native.md). |

A failed read can advance the reader and partially update the destination. If a partial update would damage live game state, load into a separate model, validate it and then swap it in. See [Errors and diagnostics](../reference/errors.md#runtime-exceptions).
