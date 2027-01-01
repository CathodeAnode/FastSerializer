---
title: Supported types
weight: 30
---

FastSerializer selects a formatter from the declared type of the value, member, element, key or value. Built-in types need no attributes or registration. Use the concrete declared type: `List<int>` works, while `IList<int>` and `object` have no automatic formatter and throw `FormatterNotRegisteredException` (or report `FSG002` in a generated model).

## C# types

| Type | Formatter and behavior |
| --- | --- |
| `bool`, numeric types, `char`, enums and other unmanaged structs | `UnmanagedFormatter<T>` copies the native layout byte for byte. Padding and native byte order are included. Pointers, `IntPtr`/`UIntPtr` and types containing native storage are rejected. |
| `string` | `Utf8StringFormatter`: `Int32` byte count (`-1` for null, `0` for empty) followed by UTF-8 bytes. Use `Utf16StringFormatter` through `[FastFormatter]` or registration for UTF-16. |
| `T?` (nullable value type) | Boolean presence byte, followed by the present value. Unmanaged `T` is copied raw; other `T` uses its resolved formatter. An absent value writes one byte. |
| `[FastSerializable]` classes and structs | Generated formatter. Classes add a leading Boolean presence byte; structs have no flag. See [Data models](models.md). |
| `T[]` | `Int32` element count followed by elements. Writing a null array throws `ArgumentNullException`. Reading reuses the destination only when its length matches the count; otherwise it assigns a new exact-length array (`Array.Empty<T>()` for zero). |
| `ArraySegment<T>`, `Memory<T>`, `ReadOnlyMemory<T>` | Writes only the selected range: `Int32` count followed by elements. Reading reuses an existing `ArraySegment<T>` or `Memory<T>` when its length matches and replaces it otherwise. `ReadOnlyMemory<T>` is always replaced with array-backed memory. |
| `List<T>` | Nullable: count `-1` means null. Writes elements in index order. Reads reuse the list and its capacity, reusing existing items by index when element formatters are used. |
| `LinkedList<T>`, `Queue<T>`, `Stack<T>` | Nullable: count `-1` means null. Preserves first-to-last, dequeue and pop order respectively. Clears and refills an existing destination. |
| `Dictionary<K,V>`, `SortedDictionary<K,V>` | Nullable: count `-1` means null. Written as keys and values. Existing destination and comparer are reused; a new destination uses the default comparer. Duplicate keys fail on read. |
| `HashSet<T>`, `SortedSet<T>` | Nullable: count `-1` means null. Existing destination and comparer are reused; a new destination uses the default comparer. Duplicate elements fail on read. |

Strings, `[FastSerializable]` classes and standard managed collections can be null. Arrays and the explicit `CollectionFormatter` reject null; `ArraySegment<T>`, `Memory<T>` and `ReadOnlyMemory<T>` are non-nullable structs. On read, `-1` restores a null reference.

Collections resolve a formatter for every element, key and value. Raw bulk variants are selected automatically when all children are raw unmanaged values (`int[]`, `List<int>`, `Dictionary<int,long>`); otherwise formatted variants call the child formatters (`List<string>`, `Dictionary<string,int>`). A raw `DictionaryFormatter<K,V>` copies `KeyValuePair<K,V>` including any padding, while the formatted variant writes each key and value separately. Choose one variant consistently for writing and reading. See [Built-in formatters](../reference/formatters.md).

Interfaces, abstract types and base types are not resolved automatically. `CollectionFormatter<TCollection,TElement>` is available explicitly for custom `ICollection<T>` types with unmanaged elements. See [Built-in formatters](../reference/formatters.md#managed-collections).

## Unity types

| Type | Formatter and behavior |
| --- | --- |
| Unmanaged Unity value types such as `Vector3`, `Vector2`, `Color` and `Quaternion` | Raw copy like other eligible unmanaged structs. |
| Unity object references such as `GameObject`, `ScriptableObject` and `Texture2D` | No built-in formatter. Store an ID or asset path and resolve it after loading. |
| `FixedList*` and `FixedString*` | Inline types resolved through `INativeList<T>` (`FixedListFormatter<TList,TElement>` or `<TList,TElement,TFormatter>`). `FixedString*` uses `byte` elements. The saved count must fit the destination's inline capacity. These types can be elements of other collections. |
| `NativeArray<T>`, `NativeList<T>`, `NativeSlice<T>`, `NativeReference<T>`, `NativeQueue<T>`, `NativeHashMap<K,V>`, `NativeParallelHashMap<K,V>`, `NativeHashSet<T>`, `NativeParallelHashSet<T>`, `NativeBitArray` | Built-in native formatters. Create the storage before serializing or deserializing; `NativeArray<T>` and `NativeSlice<T>` must already have the saved length. See [Native collections](native.md) and the [native formatter reference](../reference/formatters.md#unity-collections). |

Other `Unity.Collections` types such as `NativeParallelMultiHashMap`, `NativeText`, `UnsafeText` and `UnsafeList<T>` have no built-in formatter. Allocated native containers are rejected as elements of built-in collection formatters (`List<NativeArray<int>>`, `NativeList<NativeList<int>>`, `NativeHashMap<K, NativeArray<int>>` and so on); fixed lists and fixed strings are accepted as elements.

## Custom types

For a type without a built-in formatter, implement `IFormatter<T>`, select it with `[FastFormatter]` on a member, or register it with `FormatterProvider` for managed lookup. See [Custom formatters](custom-formatters.md) and [FormatterProvider](../reference/provider.md).
