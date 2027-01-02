---
title: DictionaryFormatter
weight: 100
---

```csharp
public readonly struct DictionaryFormatter<TKey, TValue> : IFormatter<Dictionary<TKey, TValue>?>
    where TKey : unmanaged
    where TValue : unmanaged

public readonly struct DictionaryFormatter<TKey, TValue, TKeyFormatter, TValueFormatter>
    : IFormatter<Dictionary<TKey, TValue>?>
    where TKey : notnull
    where TKeyFormatter : struct, IFormatter<TKey>
    where TValueFormatter : struct, IFormatter<TValue>
```

Writes an `Int32` count (`-1` for `null`, `0` for empty) followed by entries.

- The raw variant writes `KeyValuePair<TKey, TValue>` values byte for byte (including padding).
- The formatted variant writes each formatted key and value separately.
- Clears and refills an existing destination, preserving its comparer. New destinations use the default comparer.
- Counts below `-1`, duplicate keys, or a `null` formatted key throw `FastSerializerException`.
