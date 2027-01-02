---
title: FastSerializerReader
weight: 30
---

`CathodeAnode.FastSerializer.FastSerializerReader` is a stack-only `ref struct` that reads sequentially from a `ReadOnlySpan<byte>`. It requires no disposal and works in Burst for unmanaged operations. Pass it by `ref` to helper methods so every call advances the same cursor.

## Constructor

- `FastSerializerReader(ReadOnlySpan<byte> source)`: Starts at offset zero. Keep the source alive and unchanged while reading.

## Properties

- `int Consumed`: Bytes read so far.
- `int Remaining`: Unread bytes.

## Methods

- `T ReadUnmanaged<T>()`: Reads one unmanaged value and advances by its size. Requires `where T : unmanaged`. Insufficient bytes throw `FastSerializerException` without advancing.
- `ReadOnlySpan<byte> ReadBytes(int count)` and `ReadOnlySpan<byte> ReadBytes(long count)`: Borrows the next bytes and advances. Negative counts throw `ArgumentOutOfRangeException`; insufficient bytes throw `FastSerializerException` without advancing.
- `static T ReadAt<T>(ReadOnlySpan<byte> source, int offset)`: Reads an unmanaged value at a byte offset without advancing a cursor or checking bounds. Requires `where T : unmanaged`.

`ReadUnmanaged` and `ReadAt` bypass formatters and use native byte order. Avoid copying pointers or native container handles.

## Example

```csharp
using CathodeAnode.FastSerializer;

FastSerializerWriter writer = new FastSerializerWriter(new byte[64]);
writer.WriteUnmanaged((ushort)1);
FastSerializer.Serialize(ref writer, "Ada");

FastSerializerReader reader = new FastSerializerReader(writer.WrittenSpan);
ushort version = reader.ReadUnmanaged<ushort>();
string name = "";
FastSerializer.Deserialize(ref reader, ref name);
if (reader.Remaining != 0)
    throw new FastSerializerException("Unexpected trailing bytes.");
```

See also [FastSerializerWriter](fast-serializer-writer.md) and [Burst jobs](../guides/burst.md).
