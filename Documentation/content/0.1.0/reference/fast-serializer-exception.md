---
title: FastSerializerException
weight: 80
---

`CathodeAnode.FastSerializer.FastSerializerException` derives from `System.Exception` and is thrown for binary format and buffer errors. It is also the base class of [FormatterNotRegisteredException](formatter-not-registered-exception.md).

## Thrown when

- Input is truncated or has an invalid/negative serialized length.
- A dictionary contains duplicate keys (or a `null` formatted key), or a set contains duplicate elements.
- A `NativeArray<T>` or `NativeSlice<T>` destination length does not match the serialized length.
- A `FixedList*` / `FixedString*` serialized count exceeds the destination capacity.
- A fixed buffer is too small, or the maximum buffer/native-list length is exceeded.

Catch [FormatterNotRegisteredException](formatter-not-registered-exception.md) before `FastSerializerException` if you handle them separately.

## Related standard exceptions

- `ArgumentNullException`: Null array passed to `ArrayFormatter` or `CollectionFormatter`, null stream, null `values` in `SerializeStream`, null formatter in `Register`, or null type arguments in `RegisterGeneric`.
- `ArgumentOutOfRangeException`: Invalid `FastSerializer` constructor `initialCapacity`, negative byte count passed to `ReserveBytes` or `ReadBytes`, or negative collection count in `CollectionFormatter`.
- `ArgumentException`: Non-writable stream, uncreated source list passed to `SerializeStream`, or invalid open generic definitions passed to `RegisterGeneric`.
- `InvalidOperationException`: Uncreated destination for a native formatter, uncreated list passed to `FastSerializerWriter(NativeList<byte>)`, or a reentrant write/clear/dispose on a serializer that is already writing.
- `ObjectDisposedException`: Calling `Serialize`, `Write`, `SerializeStream`, `Deserialize` or `Clear` on a disposed `FastSerializer`. Repeated disposal is safe.
- `NotSupportedException`: A destination passed to `CollectionFormatter` cannot clear or add elements.

## Partial reads and untrusted input

A failed read can advance the reader and partially update the destination. Some built-in formatters (including formatted arrays and lists) allocate from the encoded count before validating all elements, so a byte limit alone does not bound memory use for untrusted input. Validate lengths against your own limits and avoid loading into live state when a partial update would matter. See [Memory reuse](../guides/memory.md).
