---
title: Auto-resizing buffer
linkTitle: Buffer
weight: 40
---

`FastSerializer` owns an internal pooled byte buffer that rents on the first write, doubles automatically when more space is needed, and returns to the pool on `Dispose`.

```csharp
using System;
using CathodeAnode.FastSerializer;

using FastSerializer serializer = new FastSerializer();

serializer.Serialize(42);
ReadOnlySpan<byte> first = serializer.WrittenSpan; // 4 bytes

// Reuses the same buffer and resets the previous result.
serializer.Serialize("hello");
ReadOnlySpan<byte> second = serializer.WrittenSpan;
```

- Pass an optional `initialCapacity` to `new FastSerializer(initialCapacity)` (default `4096` bytes) to size the first rented buffer.
- `WrittenSpan` views the first `WrittenCount` bytes of the current result. It is only valid until the next write, `Clear`, or `Dispose`.
- `Clear()` resets `WrittenCount` to `0` while keeping the current `Capacity`.
- `Deserialize<T>()` and `Deserialize(ref existing)` read directly from `WrittenSpan`.

If you want an independent `byte[]` instead of borrowing `WrittenSpan`, use the static helpers:

```csharp
byte[] bytes = FastSerializer.SerializeToArray(42);
int restored = FastSerializer.Deserialize<int>(bytes);
```

See [FastSerializer](../reference/fast-serializer.md) for all buffer properties and disposal rules.
