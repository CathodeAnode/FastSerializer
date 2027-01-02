---
title: Continuous serialization with streams
linkTitle: Streams
weight: 50
---

Streams are for **continuous serialization**: writing values one after another directly to a `System.IO.Stream` (such as a `FileStream`, `NetworkStream`, or `MemoryStream`) without holding the entire serialized output in memory.

> [!NOTE]
> FastSerializer does not have a deserialization stream yet. The stream API is synchronous and write-only.

## How it works

Both stream methods reuse the serializer's internal buffer to format one value at a time, then immediately write those bytes to the stream's current position:

- `serializer.Write(stream, value)` formats and writes a single value.
- `serializer.SerializeStream(stream, values)` formats and writes each item of an `IEnumerable<T>` or `NativeList<T>` one by one, finishing each stream write before requesting the next item. (`T[]` and `NativeList<T>` are iterated directly without allocating an enumerator.)

`SerializeStream` adds **no item count, separator, or framing bytes** between items. Writing `[10, 20, 30]` with `SerializeStream` emits the exact same bytes as calling `Write` three times in a row (for `10`, `20`, and `30`). By contrast, `Write(stream, array)` serializes the array itself, which includes its length prefix (`3, 10, 20, 30`).

## Example

Because `SerializeStream` writes no framing, write a count (or per-record byte length for variable-sized items) if your reader needs to know where items start and end:

```csharp
using System.IO;
using CathodeAnode.FastSerializer;

using FastSerializer serializer = new FastSerializer();
using MemoryStream stream = new MemoryStream();

int[] values = { 10, 20, 30 };
serializer.Write(stream, values.Length);
serializer.SerializeStream(stream, values);

// There is no DeserializeStream yet; read back from bytes using FastSerializerReader.
FastSerializerReader reader = new FastSerializerReader(stream.ToArray());
int count = reader.ReadUnmanaged<int>();
int[] result = new int[count];
for (int i = 0; i < count; i++)
    result[i] = reader.ReadUnmanaged<int>();
```

## Behavior to know

- Neither method flushes or disposes the stream; the caller owns it.
- After each item succeeds, `WrittenCount` and `WrittenSpan` describe that last item.
- If formatting, enumeration, or stream I/O fails partway through, items already written stay in the stream (there is no rollback).

See [FastSerializer](../reference/fast-serializer.md#stream-operations) for overload signatures and error details.
