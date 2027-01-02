---
title: NativeReferenceFormatter
weight: 220
---

```csharp
public readonly struct NativeReferenceFormatter<T, TFormatter> : IFormatter<NativeReference<T>>
    where T : unmanaged
    where TFormatter : struct, IFormatter<T>
```

Writes and reads `.Value` through `TFormatter` with no count prefix.

- Requires a created `NativeReference<T>` on both write and read (throws `InvalidOperationException` otherwise).
- Pass [`UnmanagedFormatter<T>`](unmanaged-formatter.md) as `TFormatter` for unmanaged values when calling directly or in Burst.
- You own allocation and disposal. See [Native collections](../../guides/native.md).
