---
title: NullableFormatter
weight: 20
---

```csharp
public readonly struct NullableFormatter<T> : IFormatter<T?>
    where T : unmanaged

public readonly struct NullableFormatter<T, TFormatter> : IFormatter<T?>
    where T : struct
    where TFormatter : struct, IFormatter<T>
```

Writes a one-byte Boolean presence flag: `0x00` for `null`, or `0x01` followed by the value.

- `NullableFormatter<T>` copies raw unmanaged bytes.
- `NullableFormatter<T, TFormatter>` delegates to `TFormatter`. On read, the existing value initializes the local passed to `TFormatter`.
- Reading `0x00` sets the destination to `null`.
