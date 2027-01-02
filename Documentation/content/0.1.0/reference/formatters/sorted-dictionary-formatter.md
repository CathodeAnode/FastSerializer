---
title: SortedDictionaryFormatter
weight: 110
---

```csharp
public readonly struct SortedDictionaryFormatter<TKey, TValue, TKeyFormatter, TValueFormatter>
    : IFormatter<SortedDictionary<TKey, TValue>?>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by formatted key/value pairs in comparer order.

- Clears and refills an existing destination, preserving its comparer. New destinations use the default comparer.
- Counts below `-1`, duplicate keys, or a `null` key throw `FastSerializerException`.
