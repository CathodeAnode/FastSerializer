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

- All allocated native containers must be created before both serializing and deserializing; uncreated containers throw `InvalidOperationException`.
- `NativeArray<T>` and `NativeSlice<T>` are fixed-length destinations and are never resized. Create them with the saved length before reading.
- `FixedList*` and `FixedString*` have inline storage — no creation or disposal needed. The saved count just needs to fit the destination's capacity.

{{< callout type="warning" >}}
`NativeArray<T>` and `NativeSlice<T>` must already match the saved length before deserializing, or reading throws `FastSerializerException`.
{{< /callout >}}

If a `[FastSerializable]` model contains native container fields, initialize those fields before deserializing and pass the model by `ref`. Fixed lists and fixed strings can live inside other collections; allocated native containers cannot (use flat buffers or parallel containers instead).

You own every native allocation — dispose containers in a `finally` block or with `using`, and keep backing arrays alive while using a `NativeSlice<T>`.

For using native containers inside Burst jobs, see [Burst jobs](burst.md). For per-container rules, see [Built-in formatters](../reference/formatters.md#unity-collections).
