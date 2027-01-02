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
| `ArrayFormatter<T>` and `ArrayFormatter<T,TFormatter>` | Null array throws `ArgumentNullException` on write. Includes a `Serialize(ref FastSerializerWriter, ReadOnlySpan<T>)` overload. Reuses the destination when non-null with matching length; otherwise allocates an exact-length array (`Array.Empty<T>()` for `0`). |
| `ArraySegmentFormatter<T,TFormatter>` | Reuses the destination segment when its count matches; otherwise allocates a new array-backed segment. Default segment writes count `0`. |
| `MemoryFormatter<T,TFormatter>` | Reuses the destination `Memory<T>` when its length matches; otherwise allocates a new array-backed `Memory<T>`. |
| `ReadOnlyMemoryFormatter<T,TFormatter>` | Always allocates a new array-backed `ReadOnlyMemory<T>`; never reuses the destination. |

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
| `ListFormatter<T>` and `ListFormatter<T,TFormatter>` | `List<T>`. Raw requires unmanaged `T`. Formatted reuses existing items by index for `min(count, oldCount)`, removes extras, and appends the rest. |
| `DictionaryFormatter<K,V>` | `Dictionary<K,V>` with unmanaged `K` and `V`. Writes raw `KeyValuePair<K,V>` values (including padding). |
| `DictionaryFormatter<K,V,FK,FV>` | `Dictionary<K,V>` with `K : notnull`. Writes each formatted key and value separately. |
| `SortedDictionaryFormatter<K,V,FK,FV>` | `SortedDictionary<K,V>` in comparer order. |
| `HashSetFormatter<T,F>` | `HashSet<T>` in enumeration order. Ensures capacity on read. |
| `SortedSetFormatter<T,F>` | `SortedSet<T>` in comparer order. |
| `LinkedListFormatter<T,F>` | `LinkedList<T>` from first to last. |
| `QueueFormatter<T,F>` | `Queue<T>` in dequeue order. |
| `StackFormatter<T,F>` | `Stack<T>`. Writes bottom-to-top via `ToArray()` in reverse so pop order is preserved on read. |
| `CollectionFormatter<TCollection,TElement>` | Explicit only (`ICollection<TElement>, new()` with unmanaged `TElement`). No null marker; null throws `ArgumentNullException` on write. Clears and calls `Add` on read (throws `NotSupportedException` if unsupported). |

## Unity collections

Use unmanaged elements, keys and values. Set elements and map keys must implement `IEquatable<T>`. Allocated containers must be created before both serializing and deserializing (or `InvalidOperationException` is thrown), and you own disposal. Negative counts, duplicate keys/elements, length mismatches on fixed-length containers, and counts exceeding fixed-list capacity throw `FastSerializerException`.

Allocated native containers cannot be elements of built-in collection formatters; fixed types can. See [Native collections](../guides/native.md) for usage and a round-trip example.

| Formatter | Target and behavior |
| --- | --- |
| `FixedListFormatter<TList,TElement>` and `FixedListFormatter<TList,TElement,TFormatter>` | `TList : unmanaged, INativeList<TElement>` (including `FixedList*` and `FixedString*`, where `TElement` is `byte`). Inline storage, with no creation or disposal. Writes `Int32` count + elements. Capacity is not encoded, so any destination that fits the serialized count works. |
| `NativeArrayFormatter<T>` and `NativeArrayFormatter<T,TFormatter>` | `NativeArray<T>`. Writes `Int32` length + elements. Destination `Length` must match exactly (never resized). |
| `NativeListFormatter<T>` and `NativeListFormatter<T,TFormatter>` | `NativeList<T>`. Writes `Int32` count + elements. Raw calls `ResizeUninitialized(count)`; formatted reuses existing items by index and grows as needed. |
| `NativeSliceFormatter<T,TFormatter>` | `NativeSlice<T>` (must have `Stride != 0`). Writes `Int32` length + formatted elements. Destination `Length` must match exactly; preserves stride and elements outside the slice. |
| `NativeReferenceFormatter<T,TFormatter>` | `NativeReference<T>`. Writes/reads `.Value` with no count prefix. |
| `NativeBitArrayFormatter` | `NativeBitArray`. Writes `Int32` bit length + `(length + 7) / 8` packed bytes (LSB first). Calls `Resize(length)` on read. |
| `NativeQueueFormatter<T,TFormatter>` | `NativeQueue<T>`. Writes `Int32` count + elements in dequeue order. Clears and refills on read. |
| `NativeHashSetFormatter<T,TFormatter>` and `NativeParallelHashSetFormatter<T,TFormatter>` | `NativeHashSet<T>` / `NativeParallelHashSet<T>`. Clears and refills on read. |
| `NativeHashMapFormatter<K,V,FK,FV>` and `NativeParallelHashMapFormatter<K,V,FK,FV>` | `NativeHashMap<K,V>` / `NativeParallelHashMap<K,V>`. Clears and refills on read. |

Fixed-list and fixed-string formatters require no native allocation and can be used as elements of managed or native collections. When a native formatter takes child formatter type arguments, pass `UnmanagedFormatter<T>` for unmanaged child values when calling it directly or in Burst.
