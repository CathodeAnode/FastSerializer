---
title: Built-in formatters
weight: 40
---

All built-in formatters live in `CathodeAnode.FastSerializer.Formatters`. Each is a readonly struct implementing `IFormatter<T>`. Use a formatter on a member with `[FastFormatter]`, pass it as a type argument to another formatter, or call it directly with a reader and writer. The managed registry and the source generator select these same formatter types automatically.

In the tables below, `TFormatter`, `F`, `FK` and `FV` stand for concrete structs implementing the formatter for the corresponding child type. Built-in formatter structs have no state and are created with `new` or `default`.

## Raw and formatted variants

Formatters with a raw variant and a formatted variant select automatically between them:

- A raw variant copies unmanaged values in native layout. It includes any padding inside element structs.
- The formatted variant calls a child formatter for each element, key or value.
- Automatic selection uses a bulk raw variant only when every child resolves to `UnmanagedFormatter<T>`. Otherwise it constructs the formatted variant with the resolved child formatters. For example, `List<int>` uses `ListFormatter<int>`, `List<string>` uses `ListFormatter<string, Utf8StringFormatter>`, and `Dictionary<int,long>` uses the raw `DictionaryFormatter<int,long>`.
- Raw and formatted variants have different byte layouts. Use the same variant when writing and reading. A raw dictionary copies `KeyValuePair<K,V>` including padding, while a formatted dictionary writes a key and value separately.

## Scalars and strings

| Formatter | Representation |
| --- | --- |
| `UnmanagedFormatter<T>` | Raw copy of unmanaged `T` with no prefix. `T` is written and read with `WriteUnmanaged`/`ReadUnmanaged`. Avoid pointers and native storage handles. |
| `NullableFormatter<T>` | `T : unmanaged`. One Boolean presence byte; when present, the raw unmanaged value follows. Read sets the destination to `null` when absent. |
| `NullableFormatter<T, TFormatter>` | `T : struct`. One Boolean presence byte; when present, `TFormatter` reads or writes the value. On read, the existing value initializes the local passed to the formatter. |
| `Utf8StringFormatter` | Default for `string`. `Int32` UTF-8 byte count (`-1` null, `0` empty) followed by UTF-8 bytes. |
| `Utf16StringFormatter` | `Int32` UTF-16 code-unit count (`-1` null, `0` empty) followed by code units in native byte order. |

Both string formatters reject counts below `-1` with `FastSerializerException`.

## Arrays and memory

These formatters write an `Int32` element count followed by the elements. None has a null marker. The count must be nonnegative; a negative count throws `FastSerializerException` on read.

| Formatter | Read behavior |
| --- | --- |
| `ArrayFormatter<T>` and `ArrayFormatter<T,TFormatter>` | Writing a null array throws `ArgumentNullException`. Both have a `Serialize(ref FastSerializerWriter, ReadOnlySpan<T>)` overload that writes a range without allocating. Reading reuses the destination only when it is non-null and its length equals the stored count; otherwise it assigns a new exact-length array, or `Array.Empty<T>()` for zero. The raw variant requires unmanaged `T`; the formatted variant calls `TFormatter` for each item. |
| `ArraySegmentFormatter<T,TFormatter>` | Writes the segment's span. Reading reuses the destination segment when its count matches; otherwise it assigns `new ArraySegment<T>(new T[count])`. Elements are read through `TFormatter`. A default segment writes count zero. |
| `MemoryFormatter<T,TFormatter>` | Writes the memory's span. Reading reuses the existing `Memory<T>` when its length matches; otherwise it assigns `new Memory<T>(new T[count])`. Elements are read through `TFormatter`. |
| `ReadOnlyMemoryFormatter<T,TFormatter>` | Writes the memory's span. Reading always assigns a new array-backed `ReadOnlyMemory<T>`; it never reuses the destination. |

```csharp
using System;
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;

int[] values = new int[] { 1, 2, 3 };
FastSerializerWriter writer = new FastSerializerWriter(new byte[32]);
ArrayFormatter<int> formatter = new ArrayFormatter<int>();
formatter.Serialize(ref writer, values.AsSpan(1));

FastSerializerReader reader = new FastSerializerReader(writer.WrittenSpan);
int[] result = Array.Empty<int>();
formatter.Deserialize(ref reader, ref result); // [2, 3]
```

## Managed collections

Except for `CollectionFormatter`, the managed collection formatters support null with an `Int32` count of `-1`; `0` means empty. Counts below `-1` throw `FastSerializerException` on read. Existing destinations are reused, and comparers are preserved; new destinations use the default comparer. Duplicate set elements and duplicate or null dictionary keys fail on read.

| Formatter | Target and behavior |
| --- | --- |
| `ListFormatter<T>` and `ListFormatter<T,TFormatter>` | `List<T>`. Raw `ListFormatter<T>` requires unmanaged `T` and writes raw elements. The formatted variant calls `TFormatter` per element. Reading reuses the list and its capacity; the formatted variant also reuses existing items by index for `min(count, oldCount)`, removes extra items and appends missing items. `-1` sets the reference to `null`. |
| `DictionaryFormatter<K,V>` | `Dictionary<K,V>` with unmanaged `K` and `V`. Writes count and raw `KeyValuePair<K,V>` values, including any padding. Read clears and refills an existing dictionary or creates one, preserving an existing comparer. Duplicate keys throw `FastSerializerException`. |
| `DictionaryFormatter<K,V,FK,FV>` | `Dictionary<K,V>` with `K : notnull`. Writes count and each formatted key and value. Read clears and refills an existing dictionary or creates one, preserving an existing comparer. Null or duplicate keys throw `FastSerializerException`. |
| `SortedDictionaryFormatter<K,V,FK,FV>` | `SortedDictionary<K,V>` in comparer order. Writes count and formatted key/value pairs. Read clears and refills an existing sorted dictionary, preserving its comparer, or creates one with the default comparer. Null or duplicate keys throw `FastSerializerException`. |
| `HashSetFormatter<T,F>` | `HashSet<T>` in enumeration order. Read clears and refills an existing set (ensuring capacity for the count) or creates one sized for the count, preserving an existing comparer. Duplicate elements throw `FastSerializerException`. |
| `SortedSetFormatter<T,F>` | `SortedSet<T>` in comparer order. Read clears and refills an existing set, preserving its comparer, or creates one with the default comparer. Duplicate elements throw `FastSerializerException`. |
| `LinkedListFormatter<T,F>` | `LinkedList<T>` from first to last. Read clears and refills an existing list or creates one, adding elements in order. |
| `QueueFormatter<T,F>` | `Queue<T>` in dequeue order. Read clears and refills an existing queue or creates one, enqueuing elements in order. |
| `StackFormatter<T,F>` | `Stack<T>`. Write uses `ToArray()` in reverse to write bottom-to-top. Read clears and refills an existing stack or creates one and pushes in read order, preserving pop order. |
| `CollectionFormatter<TCollection,TElement>` | Explicit only: not selected automatically. Targets any `TCollection : ICollection<TElement>, new()` with unmanaged `TElement`. Writing rejects null with `ArgumentNullException` and writes an `Int32` count plus raw elements with no null marker. Reading creates the collection or clears the existing one, then calls `Add` for each element; it requires `Clear` and `Add`, throwing `NotSupportedException` if they are unsupported. |

## Unity collections

Use unmanaged elements, keys and values. Set elements must implement `IEquatable<T>` and map keys must implement `IEquatable<TKey>`. Allocated containers must be created before both serializing and deserializing, or the formatter throws `InvalidOperationException`. The caller owns allocation and disposal. Allocated native containers cannot be elements of built-in collection formatters; fixed types can. See [Native collections](../guides/native.md) for usage and a round-trip example.

| Formatter | Target and behavior |
| --- | --- |
| `FixedListFormatter<TList,TElement>` and `FixedListFormatter<TList,TElement,TFormatter>` | `TList : unmanaged, INativeList<TElement>`, including Unity `FixedList*` and `FixedString*` types (`TElement` is `byte` for fixed strings). Inline storage; no creation or disposal. Writes `Int32` count followed by elements. Read rejects a count below zero or above the destination `Capacity` with `FastSerializerException`, sets `Length`, copies raw bytes or calls `TFormatter` per element, and resets newly exposed slots to `default` before formatting. Encoded data does not include capacity, so a different destination capacity works when the count fits. |
| `NativeArrayFormatter<T>` and `NativeArrayFormatter<T,TFormatter>` | `NativeArray<T>`. Both require a created array. Write `Int32` length followed by elements. Read requires the saved count to equal the destination `Length`; a mismatch throws `FastSerializerException` with message `The serialized length must match the destination array length.` The array is never resized. |
| `NativeListFormatter<T>` and `NativeListFormatter<T,TFormatter>` | `NativeList<T>`. Both require a created list. Write `Int32` count followed by elements. Read rejects a negative count; the raw variant calls `ResizeUninitialized(count)`, while the formatted variant resizes to `min(count, oldLength)`, reuses those elements by index and adds the rest. The list can grow. |
| `NativeSliceFormatter<T,TFormatter>` | `NativeSlice<T>`. Requires a created slice (`Stride != 0`). Write `Int32` length followed by each element through `TFormatter`. Read requires the saved count to equal the destination `Length`; a mismatch throws `FastSerializerException` with message `The serialized length must match the destination slice length.` It reads each element into a local and assigns it back, preserving stride and elements outside the slice. |
| `NativeReferenceFormatter<T,TFormatter>` | `NativeReference<T>`. Requires a created reference. Writes and reads `.Value` through `TFormatter` with no count prefix. |
| `NativeBitArrayFormatter` | `NativeBitArray`. Requires a created bit array. Writes `Int32` bit length followed by `(length + 7) / 8` packed bytes, least significant bit first. Read rejects a negative length with `FastSerializerException`, calls `Resize(length)` and sets the bits. |
| `NativeQueueFormatter<T,TFormatter>` | `NativeQueue<T>`. Requires a created queue. Writes `Int32` count followed by elements in dequeue order. Read rejects a negative count, clears and enqueues elements in order. |
| `NativeHashSetFormatter<T,TFormatter>` and `NativeParallelHashSetFormatter<T,TFormatter>` | `NativeHashSet<T>` and `NativeParallelHashSet<T>`. Require a created set. Write `Int32` count followed by elements. Read rejects a negative count, clears the set and adds elements; duplicates throw `FastSerializerException`. |
| `NativeHashMapFormatter<K,V,FK,FV>` and `NativeParallelHashMapFormatter<K,V,FK,FV>` | `NativeHashMap<K,V>` and `NativeParallelHashMap<K,V>`. Require a created map. Write `Int32` count followed by formatted key/value pairs. Read rejects a negative count, clears the map and adds pairs; duplicate keys throw `FastSerializerException`. |

Fixed-list and fixed-string formatters require no native allocation and can be used as elements of managed or native collections. When a native formatter takes child formatter type arguments, pass `UnmanagedFormatter<T>` for unmanaged child values when calling it directly or in Burst.
