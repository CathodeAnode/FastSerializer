---
title: StackFormatter
weight: 160
---

```csharp
public readonly struct StackFormatter<T, TFormatter> : IFormatter<Stack<T>?>
    where TFormatter : struct, IFormatter<T>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by elements bottom-to-top (via `ToArray()` in reverse) so pop order is preserved on read.

- Clears and refills an existing stack, pushing elements in read order.
- Counts below `-1` throw `FastSerializerException`.
