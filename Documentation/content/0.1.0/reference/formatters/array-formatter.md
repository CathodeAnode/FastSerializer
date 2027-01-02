---
title: ArrayFormatter
weight: 50
---

```csharp
public readonly struct ArrayFormatter<TElement> : IFormatter<TElement[]>
    where TElement : unmanaged

public readonly struct ArrayFormatter<T, TFormatter> : IFormatter<T[]>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` element count followed by the elements (no null marker).

- Writing a `null` array throws `ArgumentNullException`.
- Negative counts throw `FastSerializerException` on read.
- Both variants include `Serialize(ref FastSerializerWriter writer, ReadOnlySpan<T> value)` to write a slice without allocating.
- On read, reuses the destination when non-null with matching length; otherwise allocates an exact-length array (`Array.Empty<T>()` for `0`).

```csharp
using System;
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;

int[] values = new int[] { 1, 2, 3 };
FastSerializerWriter writer = new FastSerializerWriter(new byte[32]);
ArrayFormatter<int> formatter = new ArrayFormatter<int>();
formatter.Serialize(ref writer, values.AsSpan(1));

FastSerializerReader reader = new FastSerializerReader(writer.WrittenSpan);
int[] result = Array.Empty<int>();
formatter.Deserialize(ref reader, ref result); // [2, 3]
```
