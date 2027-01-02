---
title: Utf8StringFormatter
weight: 30
---

```csharp
public readonly struct Utf8StringFormatter : IFormatter<string?>
```

Default formatter for `string`.

- Writes an `Int32` UTF-8 byte count (`-1` for `null`, `0` for empty) followed by UTF-8 bytes.
- Rejects counts below `-1` with `FastSerializerException`.
