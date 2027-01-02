---
title: Built-in formatters
weight: 110
cascade:
    - target: { kind: page }
      params:
          sidebar:
              exclude: true
---

All built-in formatters live in `CathodeAnode.FastSerializer.Formatters`. Each is a stateless `readonly struct` implementing [`IFormatter<T>`](../i-formatter.md).

Formatters with both a raw and formatted variant select automatically:

- Raw variants copy unmanaged values in native layout (including struct padding).
- Formatted variants call a child formatter for each element, key, or value.
- Automatic selection uses a bulk raw variant only when every child resolves to [`UnmanagedFormatter<T>`](unmanaged-formatter.md).
- Raw and formatted variants have different byte layouts; use the same variant for writing and reading.

## Scalars and strings

- [UnmanagedFormatter](unmanaged-formatter.md)
- [NullableFormatter](nullable-formatter.md)
- [Utf8StringFormatter](utf8-string-formatter.md)
- [Utf16StringFormatter](utf16-string-formatter.md)

## Arrays and memory

- [ArrayFormatter](array-formatter.md)
- [ArraySegmentFormatter](array-segment-formatter.md)
- [MemoryFormatter](memory-formatter.md)
- [ReadOnlyMemoryFormatter](read-only-memory-formatter.md)

## Managed collections

- [ListFormatter](list-formatter.md)
- [DictionaryFormatter](dictionary-formatter.md)
- [SortedDictionaryFormatter](sorted-dictionary-formatter.md)
- [HashSetFormatter](hash-set-formatter.md)
- [SortedSetFormatter](sorted-set-formatter.md)
- [LinkedListFormatter](linked-list-formatter.md)
- [QueueFormatter](queue-formatter.md)
- [StackFormatter](stack-formatter.md)
- [CollectionFormatter](collection-formatter.md)

## Unity collections

- [FixedListFormatter](fixed-list-formatter.md)
- [NativeArrayFormatter](native-array-formatter.md)
- [NativeListFormatter](native-list-formatter.md)
- [NativeSliceFormatter](native-slice-formatter.md)
- [NativeReferenceFormatter](native-reference-formatter.md)
- [NativeBitArrayFormatter](native-bit-array-formatter.md)
- [NativeQueueFormatter](native-queue-formatter.md)
- [NativeHashSetFormatter](native-hash-set-formatter.md)
- [NativeParallelHashSetFormatter](native-parallel-hash-set-formatter.md)
- [NativeHashMapFormatter](native-hash-map-formatter.md)
- [NativeParallelHashMapFormatter](native-parallel-hash-map-formatter.md)
