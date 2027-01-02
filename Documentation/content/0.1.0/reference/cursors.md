---
title: Reader and writer
weight: 20
---

`FastSerializerWriter` and `FastSerializerReader` are stack-only `ref struct` types in `CathodeAnode.FastSerializer`. They track a position in caller-owned memory, require no disposal and work in Burst for supported unmanaged operations. Pass them by `ref` to helper methods so every call advances the same cursor.

## Combine raw values and formatters

The first two bytes hold a version number. The static [FastSerializer](serializer.md) calls use the managed string formatter for the name. Pass only the written part of the buffer to the reader.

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

## FastSerializerWriter

| Member | Effect |
| --- | --- |
| `FastSerializerWriter(Span<byte> destination)` | Writes from offset zero into fixed storage. Requests beyond the remaining space throw `FastSerializerException`. |
| `FastSerializerWriter(NativeList<byte> destination)` | Appends to a created native list and grows it with `ResizeUninitialized`. An uncreated list throws `InvalidOperationException`. The caller owns the list. |
| `int WrittenCount` | Total bytes written, including any bytes already present in a native list. |
| `int Remaining` | Bytes available before growth is required. |
| `ReadOnlySpan<byte> WrittenSpan` | All written bytes, including any pre-existing list prefix. |
| `void WriteUnmanaged<T>(in T value)` | Copies the native representation of unmanaged `T` and advances by `sizeof(T)`. |
| `void WriteBytes(ReadOnlySpan<byte> bytes)` | Copies bytes without a length prefix and advances. Self-append is safe when growth moves the buffer. |
| `Span<byte> ReserveBytes(int count)` and `Span<byte> ReserveBytes(long count)` | Advances immediately and returns the reserved span. Fill every reserved byte before relying on the output. |
| `static void WriteAt<T>(Span<byte> destination, int offset, in T value)` | Writes an unmanaged value at a byte offset without advancing a cursor or checking bounds. |

`WriteUnmanaged` and `WriteAt` require `where T : unmanaged`. Negative counts throw `ArgumentOutOfRangeException`; insufficient fixed storage or a maximum length overflow throws `FastSerializerException`. Finish using a writer span before the next write: growth or native-list resizing can invalidate it.

## FastSerializerReader

| Member | Effect |
| --- | --- |
| `FastSerializerReader(ReadOnlySpan<byte> source)` | Starts at offset zero. Keep the source alive and unchanged while reading. |
| `int Consumed` | Bytes read so far. |
| `int Remaining` | Unread bytes. |
| `T ReadUnmanaged<T>()` | Reads one unmanaged value and advances by its size. Insufficient bytes throw `FastSerializerException` without advancing. |
| `ReadOnlySpan<byte> ReadBytes(int count)` and `ReadOnlySpan<byte> ReadBytes(long count)` | Borrows the next bytes and advances. Negative counts throw `ArgumentOutOfRangeException`; insufficient bytes throw `FastSerializerException` without advancing. |
| `static T ReadAt<T>(ReadOnlySpan<byte> source, int offset)` | Reads an unmanaged value at a byte offset without advancing a cursor or checking bounds. |

`ReadUnmanaged` and `ReadAt` require `where T : unmanaged`. They bypass formatters and use native byte order. Avoid copying pointers or native container handles.

## Bounds and fixed offsets

Sequential operations check available space. For large counts, compute the byte length with a 64-bit expression such as `(long)count * sizeof(int)` to avoid integer overflow.

**`ReadAt` and `WriteAt` perform no bounds checks.** Ensure the offset is nonnegative and the entire value fits. Reserve enough space first — this is the pattern generated code uses when batching consecutive fixed-size fields:

```csharp
FastSerializerWriter writer = new FastSerializerWriter(new byte[2 * sizeof(int)]);
Span<byte> block = writer.ReserveBytes(2 * sizeof(int));
FastSerializerWriter.WriteAt(block, 0, 10);
FastSerializerWriter.WriteAt(block, sizeof(int), 20);
int second = FastSerializerReader.ReadAt<int>(block, sizeof(int));
```

Both types are compatible with Burst when reading and writing unmanaged values and when calling concrete formatters or generated methods directly. Do not call the managed registry or `FastSerializer` instance API inside a job; see [Burst jobs](../guides/burst.md).
