---
title: UnmanagedFormatter
weight: 10
---

```csharp
public readonly struct UnmanagedFormatter<T> : IFormatter<T>
    where T : unmanaged
```

Copies the raw native bytes of unmanaged `T` with no length prefix, using `WriteUnmanaged` / `ReadUnmanaged`.

Avoid pointers, `IntPtr`/`UIntPtr`, and types containing native storage handles; see [Supported types](../../guides/types.md).
