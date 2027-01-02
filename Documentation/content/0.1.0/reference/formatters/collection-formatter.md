---
title: CollectionFormatter
weight: 170
---

```csharp
public readonly struct CollectionFormatter<TCollection, TElement> : IFormatter<TCollection>
    where TCollection : ICollection<TElement>, new()
    where TElement : unmanaged
```

Explicit only; not selected automatically by `FormatterProvider`.

- Writes an `Int32` count followed by raw elements (no null marker).
- Writing a `null` collection throws `ArgumentNullException`.
- On read, clears the existing collection (or creates one) and calls `Add` for each element. Throws `NotSupportedException` if `Clear` or `Add` is unsupported.
- Negative counts throw `FastSerializerException`.
