---
title: Utf16StringFormatter
weight: 40
---

```csharp
public readonly struct Utf16StringFormatter : IFormatter<string?>
```

Alternative UTF-16 formatter for `string`. Use it with [`[FastFormatter]`](../fast-formatter-attribute.md) or register it via [FormatterProvider](../provider.md).

- Writes an `Int32` UTF-16 code-unit count (`-1` for `null`, `0` for empty) followed by code units in native byte order.
- Rejects counts below `-1` with `FastSerializerException`.
