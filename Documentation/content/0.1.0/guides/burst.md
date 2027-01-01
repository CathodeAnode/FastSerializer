---
title: Burst jobs
linkTitle: Burst jobs
weight: 80
---

Burst cannot call the managed `FastSerializer` instance API or `FormatterProvider`. In a job, construct a `FastSerializerWriter` or `FastSerializerReader` over unmanaged memory and call a concrete formatter struct or a generated method whose member types are Burst-compatible. Both cursors are `ref struct` types and work in Burst with unmanaged values.

Generated code and explicit formatter calls select formatters at compile time and ignore runtime `FormatterProvider` registrations. Generated methods for classes, managed arrays, strings and managed collections are not Burst-compatible; generated structs whose members use Burst-compatible types are.

If your scripts use an assembly definition, reference `Unity.Burst`, `Unity.Collections` and `CathodeAnode.FastSerializer`.

```csharp
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

[BurstCompile]
public struct PackInventoryJob : IJob
{
    [ReadOnly] public NativeArray<int> Items;
    public NativeList<byte> Output;

    public void Execute()
    {
        FastSerializerWriter writer = new FastSerializerWriter(Output);
        NativeArrayFormatter<int> formatter = new NativeArrayFormatter<int>();
        NativeArray<int> items = Items;
        formatter.Serialize(ref writer, in items);
    }
}

public static class InventoryJobs
{
    public static int RoundTrip()
    {
        using NativeArray<int> items = new NativeArray<int>(new[] { 42 }, Allocator.TempJob);
        using NativeList<byte> output = new NativeList<byte>(Allocator.TempJob);
        PackInventoryJob job = new PackInventoryJob { Items = items, Output = output };
        job.Schedule().Complete();

        FastSerializerReader reader = new FastSerializerReader(output.AsArray().AsReadOnlySpan());
        NativeArray<int> restored = new NativeArray<int>(1, Allocator.Temp);
        try
        {
            NativeArrayFormatter<int> formatter = new NativeArrayFormatter<int>();
            formatter.Deserialize(ref reader, ref restored);
            return restored[0];
        }
        finally
        {
            restored.Dispose();
        }
    }
}
```

## Writer and reader lifetime

`new FastSerializerWriter(NativeList<byte>)` appends to the list's existing contents. `WrittenCount` and `WrittenSpan` include any prefix already in the list. Clear the list before scheduling a job if you want to replace the previous value. Give the job exclusive access to the output and finish reading before resizing or disposing it. `FastSerializerWriter(Span<byte>)` instead writes into fixed storage from offset zero and throws `FastSerializerException` when the value does not fit.

`NativeArrayFormatter<int>` writes an `Int32` count followed by the raw elements, so `RoundTrip` creates a `NativeArray<int>` with the saved length before reading. If you pack multiple values, read them in the same order with matching formatters and check `reader.Remaining` when trailing bytes are invalid.

For generated structs, call the generated methods directly:

```csharp
[FastSerializable]
public partial struct Hit
{
    public int Damage;
    public float Time;
}

// Inside a Burst-compatible method or job:
Hit.Serialize(ref writer, in hit);
Hit.Deserialize(ref reader, ref hit);
```

## Choosing formatters

Use concrete formatter structs, not `FormatterProvider`. Formatters with raw and formatted variants select a variant by their generic arguments: `NativeArrayFormatter<T>` and `NativeListFormatter<T>` require unmanaged elements; `NativeSliceFormatter<T,TFormatter>`, `NativeQueueFormatter<T,TFormatter>`, `NativeHashSetFormatter<T,TFormatter>`, `NativeParallelHashSetFormatter<T,TFormatter>`, `NativeHashMapFormatter<K,V,FK,FV>`, `NativeParallelHashMapFormatter<K,V,FK,FV>` and `NativeReferenceFormatter<T,TFormatter>` take explicit child formatters. Pass `UnmanagedFormatter<T>` as the child for unmanaged values.

Built-in formatter structs are instantiated with `new` or `default` and have no managed state. Allocate every native destination before reading and dispose all native allocations yourself. See [Native collections](native.md) and [Built-in formatters](../reference/formatters.md#unity-collections).
