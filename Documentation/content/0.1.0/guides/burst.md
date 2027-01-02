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
public struct PackBufferJob : IJob
{
    [ReadOnly] public NativeArray<int> Values;
    public NativeList<byte> Output;

    public void Execute()
    {
        FastSerializerWriter writer = new FastSerializerWriter(Output);
        NativeArrayFormatter<int> formatter = new NativeArrayFormatter<int>();
        NativeArray<int> values = Values;
        formatter.Serialize(ref writer, in values);
    }
}

public static class BufferJobs
{
    public static int RoundTrip()
    {
        using NativeArray<int> values = new NativeArray<int>(new[] { 42 }, Allocator.TempJob);
        using NativeList<byte> output = new NativeList<byte>(Allocator.TempJob);
        PackBufferJob job = new PackBufferJob { Values = values, Output = output };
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

`new FastSerializerWriter(NativeList<byte>)` appends to whatever is already in the list, so clear it before scheduling if you want to overwrite previous output. `FastSerializerWriter(Span<byte>)` writes into fixed storage from offset zero and throws `FastSerializerException` if the data does not fit.

Keep the native output alive until you finish reading, and check `reader.Remaining` when trailing bytes should be treated as invalid.

For generated structs, call the generated methods directly:

```csharp
[FastSerializable]
public partial struct Sample
{
    public int Value;
    public float Timestamp;
}

// Inside a Burst-compatible method or job:
Sample.Serialize(ref writer, in sample);
Sample.Deserialize(ref reader, ref sample);
```

## Choosing formatters

Use concrete formatter structs (created with `new` or `default`), not `FormatterProvider`. Some native formatters take child formatter type arguments; pass `UnmanagedFormatter<T>` for unmanaged element/key/value types. See [Built-in formatters](../reference/formatters/_index.md#unity-collections) for the exact signatures and [Native collections](native.md) for allocation and length rules.
