---
title: FastSerializerWriter
weight: 20
---

`CathodeAnode.FastSerializer.FastSerializerWriter` is a stack-only `ref struct` that writes sequentially into caller-owned memory. It requires no disposal and works in Burst for unmanaged operations. Pass it by `ref` to helper methods so every call advances the same cursor.

## Constructors

- `FastSerializerWriter(Span<byte> destination)`: Writes from offset zero into fixed storage. Requests beyond the remaining space throw `FastSerializerException`.
- `FastSerializerWriter(NativeList<byte> destination)`: Appends to a created native list and grows it with `ResizeUninitialized`. An uncreated list throws `InvalidOperationException`. The caller owns the list.

## Properties

- `int WrittenCount`: Total bytes written, including any bytes already present in a native list.
- `int Remaining`: Bytes available before growth is required.
- `ReadOnlySpan<byte> WrittenSpan`: All written bytes, including any pre-existing list prefix.

## Methods

- `void WriteUnmanaged<T>(in T value)`: Copies the native representation of unmanaged `T` and advances by `sizeof(T)`. Requires `where T : unmanaged`.
- `void WriteBytes(ReadOnlySpan<byte> bytes)`: Copies bytes without a length prefix and advances. Self-append is safe when growth moves the buffer.
- `Span<byte> ReserveBytes(int count)` and `Span<byte> ReserveBytes(long count)`: Advances immediately and returns the reserved span. Fill every reserved byte before relying on the output.
- `static void WriteAt<T>(Span<byte> destination, int offset, in T value)`: Writes an unmanaged value at a byte offset without advancing a cursor or checking bounds. Requires `where T : unmanaged`.

Negative counts throw `ArgumentOutOfRangeException`; insufficient fixed storage or a maximum length overflow throws `FastSerializerException`. Finish using a returned span before the next write, because growth or native-list resizing can invalidate it.

## Bounds and fixed offsets

For large counts, compute the byte length with a 64-bit expression such as `(long)count * sizeof(int)` to avoid integer overflow.

**`WriteAt` performs no bounds checks.** Reserve enough space first. This is the pattern generated code uses when batching consecutive fixed-size fields:

```csharp
FastSerializerWriter writer = new FastSerializerWriter(new byte[2 * sizeof(int)]);
Span<byte> block = writer.ReserveBytes(2 * sizeof(int));
FastSerializerWriter.WriteAt(block, 0, 10);
FastSerializerWriter.WriteAt(block, sizeof(int), 20);
```

See also [FastSerializerReader](fast-serializer-reader.md) and [Burst jobs](../guides/burst.md).
