---
title: Writing to streams
linkTitle: Streams
weight: 50
---

Use `Write` to send one value to a writable `System.IO.Stream`, or `SerializeStream` to send each item of a sequence. Neither flushes nor disposes the stream, and the stream API is synchronous and write-only.

## One value or a sequence

Suppose `scores` is an `int[]` containing `10`, `20` and `30`.

| Call | Values written |
| --- | --- |
| `serializer.Write(stream, scores)` | `3, 10, 20, 30` |
| `serializer.SerializeStream(stream, scores)` | `10, 20, 30` |

`SerializeStream` writes each item independently with no count or framing, so your reader needs to know how many items to expect. There is no built-in `DeserializeStream` — read items back with a [`FastSerializerReader`](../reference/cursors.md):

```csharp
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

For variable-sized records, prefix each payload with its byte length, validate it, and read each record with a `FastSerializerReader`.

## Safety and overloads

`SerializeStream` accepts either an `IEnumerable<T>` or a created `NativeList<T>`. Each item reuses the serializer's buffer; if formatting or I/O fails partway through, items already written stay in the stream (there is no rollback). When overwriting an important save file, write to a temp file and swap it into place once the write succeeds.

See [FastSerializer](../reference/serializer.md#stream-operations) for exact overload signatures and argument checks.
