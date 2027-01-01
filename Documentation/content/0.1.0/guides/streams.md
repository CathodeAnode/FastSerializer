---
title: Writing to streams
linkTitle: Streams
weight: 50
---

Use `Write` to send one formatted value to a writable `System.IO.Stream`. Use `SerializeStream` to send each item of a sequence. Both start at the stream's current position, leave the stream open and do not flush it; call `Flush`, dispose the stream, or wrap it in a `using` statement yourself. The stream API is synchronous and write-only and uses managed formatter lookup.

## One value or a sequence

Suppose `scores` is an `int[]` containing `10`, `20` and `30`. Each number occupies four bytes with the default formatter.

| Call | Values written |
| --- | --- |
| `serializer.Write(stream, scores)` | `3, 10, 20, 30` |
| `serializer.SerializeStream(stream, scores)` | `10, 20, 30` |

Only the array formatter writes the count. `SerializeStream` formats each element independently and adds no count or framing, so the reader must know how many items to expect.

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using CathodeAnode.FastSerializer;

public static class ScoreLog
{
    public static int[] RoundTrip(IReadOnlyCollection<int> scores)
    {
        using FastSerializer serializer = new FastSerializer();
        using MemoryStream stream = new MemoryStream();
        serializer.Write(stream, scores.Count);
        serializer.SerializeStream(stream, scores);

        FastSerializerReader reader = new FastSerializerReader(stream.ToArray());
        int count = reader.ReadUnmanaged<int>();
        if (count < 0 || (long)count * sizeof(int) != reader.Remaining)
            throw new InvalidDataException("Unexpected score count.");

        int[] result = new int[count];
        for (int i = 0; i < count; i++)
            result[i] = reader.ReadUnmanaged<int>();
        return result;
    }
}
```

This example assumes the default four-byte raw `int` representation. For variable-sized records, prefix each payload with its byte length, validate that length against your limit, and read the payload bytes with a [`FastSerializerReader`](../reference/cursors.md).

## Overloads and enumeration

- `SerializeStream<T>(Stream stream, IEnumerable<T> values)` enumerates lazily and iterates arrays directly. A null `values` throws `ArgumentNullException`.
- `SerializeStream<T>(Stream stream, NativeList<T> values)` requires a created native list and writes elements in index order. An uncreated list throws `ArgumentException`. Keep the list alive and unchanged during the call.
- A null stream throws `ArgumentNullException`; a non-writable stream throws `ArgumentException`.

Stream operations reuse the serializer's buffer for each item. After a successful item, `WrittenCount` and `WrittenSpan` describe that item only. An empty sequence leaves the previous result unchanged. If formatting, enumeration or stream I/O fails, items already written remain in the stream; there is no rollback. When replacing a save file, write to a temporary file and replace the old file only after the write succeeds.
