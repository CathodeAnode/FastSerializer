---
title: Native collections
linkTitle: Native collections
weight: 70
---

FastSerializer has built-in formatters for Unity native containers and inline fixed types. You choose the allocator and dispose the storage. Allocated native containers must be created before both serializing and deserializing; fixed lists and fixed strings have inline storage and only need enough capacity on read.

If your scripts use an assembly definition, reference `Unity.Collections` and `CathodeAnode.FastSerializer`.

## Restore a native list

`Deserialize<NativeList<int>>(bytes)` starts with an uncreated list and throws `InvalidOperationException`. Pass a created list by `ref` so the formatter can resize and fill it.

```csharp
using System;
using CathodeAnode.FastSerializer;
using Unity.Collections;

public static class NativeInventory
{
    public static int RestoreFirstItem()
    {
        using FastSerializer serializer = new FastSerializer();
        NativeList<int> items = new NativeList<int>(Allocator.Temp);
        try
        {
            items.Add(42);
            ReadOnlySpan<byte> bytes = serializer.Serialize(items);
            items.Clear();
            serializer.Deserialize(bytes, ref items);
            return items[0]; // 42
        }
        finally
        {
            items.Dispose();
        }
    }
}
```

## Creation and length rules

- Native containers (`NativeArray<T>`, `NativeList<T>`, `NativeSlice<T>`, `NativeReference<T>`, `NativeQueue<T>`, `NativeHashMap<K,V>`, `NativeParallelHashMap<K,V>`, `NativeHashSet<T>`, `NativeParallelHashSet<T>` and `NativeBitArray`) must be created before both serializing and deserializing. An uncreated container throws `InvalidOperationException`. A created container may resize or allocate internal storage during a read.
- `FastSerializerWriter(NativeList<byte>)` also requires a created destination list. `SerializeStream(stream, NativeList<T>)` requires a created source list and throws `ArgumentException` otherwise.
- `NativeArray<T>` and `NativeSlice<T>` are fixed-length destinations. Create them with the saved length before reading. The formatter never resizes them.
- `FixedList*` and `FixedString*` have inline storage and need no creation or disposal. On read, the saved count must fit the destination's capacity, but the capacity is not encoded, so a destination with a different capacity works.

{{< callout type="warning" >}}
`NativeArray<T>` and `NativeSlice<T>` must have the exact saved length before deserializing. A length mismatch throws `FastSerializerException` and leaves the destination unchanged. Allocate them yourself before calling `Deserialize`.
{{< /callout >}}

If a `[FastSerializable]` model contains native containers or slices, initialize those fields before deserializing into the model and pass the initialized model by `ref`. A default model has uncreated native fields and fails with `InvalidOperationException`. See [all native formatter requirements](../reference/formatters.md#unity-collections).

Fixed lists and fixed strings can be elements of other collections. Allocated native containers cannot: automatic collection formatters reject them, because a new element would have no allocated destination. Use flat buffers or parallel containers instead.

Every native allocation you create belongs to you. Dispose containers in a `finally` block or with `using`; `FastSerializer` never disposes native storage. A `NativeSlice<T>` does not own memory, so keep the backing array alive until you finish with the slice.

## Write in a Burst job and read on the main thread {#write-in-a-burst-job-and-read-on-the-main-thread}

Inside Burst, call concrete formatter structs or generated methods directly; `FastSerializer` and `FormatterProvider` are managed and cannot be used in a job. See [Burst jobs](burst.md) for a complete writer and reader example.
