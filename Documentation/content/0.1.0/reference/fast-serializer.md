---
title: FastSerializer
weight: 10
---

`CathodeAnode.FastSerializer.FastSerializer` is a sealed class implementing `IDisposable`. It owns a pooled byte buffer and selects formatters through [FormatterProvider](provider.md). Use one instance per concurrent operation.

## Buffer and lifetime

- `FastSerializer(int initialCapacity = 4096)`: Sets the minimum size of the first rented buffer in bytes (`0` to `0x7FFFFFC7`; otherwise throws `ArgumentOutOfRangeException`). The buffer is rented on the first write.
- `int Capacity`: Current buffer size in bytes (`0` before the first write). The rented array can be larger than requested.
- `int WrittenCount`: Byte count of the current result.
- `ReadOnlySpan<byte> WrittenSpan`: View over the first `WrittenCount` bytes of the current buffer.
- `void Clear()`: Resets `WrittenCount` to `0` and keeps capacity. Bytes are not erased.
- `void Dispose()`: Returns rented storage to the pool and resets `WrittenCount`. Safe to call repeatedly.

Borrowed spans expire on the next write, `Clear` or `Dispose`. The serializer is not thread-safe. While a write is in progress, including stream callbacks or sequence enumeration, calling `Serialize`, `Write`, `SerializeStream`, `Clear` or `Dispose` on the same instance throws `InvalidOperationException`. After disposal, `Serialize`, `Write`, `SerializeStream`, `Deserialize` and `Clear` throw `ObjectDisposedException`.

See [Auto-resizing buffer](../guides/buffer.md) for a quick usage example.

## In-memory operations

- `void Serialize<T>(in T value)`: Clears the previous result, writes one value into the pooled buffer, and grows as needed. Read the bytes from `WrittenSpan`. `WrittenCount` is published only after serialization succeeds.
- `T? Deserialize<T>()`: Reads one value from `WrittenSpan`, starting from `default`.
- `void Deserialize<T>(ref T? value)`: Reads one value from `WrittenSpan` into an existing destination; formatters can reuse arrays, lists, objects and other storage.

Both read overloads use managed formatter lookup, start at the beginning of `WrittenSpan`, ignore trailing bytes and leave `WrittenCount` unchanged. To reject trailing data or read a sequence, construct a [FastSerializerReader](fast-serializer-reader.md) and check `Remaining`. For a nullable value type, request it explicitly (for example `Deserialize<int?>()`). A failed read can partially update `value`; see [FastSerializerException](fast-serializer-exception.md).

## Stream operations

- `void Write<T>(Stream stream, in T value)`: Writes one formatted value at the stream's current position.
- `void SerializeStream<T>(Stream stream, IEnumerable<T> values)`: Writes each item in enumeration order with the same per-item layout as `Write`. Adds no count or framing.
- `void SerializeStream<T>(Stream stream, NativeList<T> values) where T : unmanaged`: Writes each element of a created native list in index order.

The stream must not be null and must be writable (`ArgumentNullException` for null, `ArgumentException` for non-writable). `SerializeStream` rejects a null `values` enumerable with `ArgumentNullException`, and its native-list overload rejects an uncreated list with `ArgumentException`. Methods write at the current position and neither flush nor dispose the stream.

`SerializeStream` enumerates `IEnumerable<T>` lazily and iterates arrays directly. Each item reuses the serializer's buffer: after a successful item, `WrittenCount` and `WrittenSpan` describe that item. An empty sequence leaves the previous result unchanged. If formatting, enumeration or stream I/O fails, earlier items remain in the stream; there is no rollback. See [Streams](../guides/streams.md).

## Static operations

- `static byte[] SerializeToArray<T>(in T value)`: Serializes one value using a pooled buffer internally and returns an independently owned `byte[]`.
- `static T? Deserialize<T>(ReadOnlySpan<byte> source)`: Reads one value from `source`, starting from `default`.
- `static void Deserialize<T>(ReadOnlySpan<byte> source, ref T? value)`: Reads one value from `source` into an existing destination.
- `static void Serialize<T>(ref FastSerializerWriter writer, in T value)`: Appends one value at the writer's position using managed formatter lookup.
- `static void Deserialize<T>(ref FastSerializerReader reader, ref T? value)`: Consumes one value at the reader's position using managed formatter lookup.

All static methods need no serializer instance. The `writer`/`reader` overloads use [FastSerializerWriter](fast-serializer-writer.md) and [FastSerializerReader](fast-serializer-reader.md), and differ from generated `T.Serialize` / `T.Deserialize` methods, which call compile-time formatters; see [FastSerializableAttribute](fast-serializable-attribute.md).
