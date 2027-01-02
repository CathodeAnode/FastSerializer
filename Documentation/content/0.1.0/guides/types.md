---
title: Supported types
weight: 30
---

FastSerializer picks a formatter from the concrete declared type, with no attributes or registration needed for built-in types. Interfaces and abstract types such as `IList<int>` or `object` are not resolved automatically.

## C# types

| Type | Notes |
| --- | --- |
| `bool`, numeric types, `char`, enums, unmanaged structs | Copied raw in native layout (including padding). Pointers, `IntPtr`/`UIntPtr`, and types containing native storage are rejected. |
| `string` | UTF-8 by default (nullable). Use `Utf16StringFormatter` via `[FastFormatter]` or registration for UTF-16. |
| `T?` (nullable value type) | Supported when `T` has a formatter. |
| `[FastSerializable]` classes and structs | Generated formatter. Classes are nullable; structs are not. See [Data models](models.md). |
| `T[]` | Non-nullable (`null` throws on write). Reuses the destination array when its length matches. |
| `ArraySegment<T>`, `Memory<T>`, `ReadOnlyMemory<T>` | Non-nullable slices over the selected range. |
| `List<T>`, `LinkedList<T>`, `Queue<T>`, `Stack<T>` | Nullable. Preserves order and reuses existing destinations. |
| `Dictionary<K,V>`, `SortedDictionary<K,V>` | Nullable. Preserves existing comparers; duplicate keys fail on read. |
| `HashSet<T>`, `SortedSet<T>` | Nullable. Preserves existing comparers; duplicate elements fail on read. |

Collections of raw unmanaged values (like `int[]`, `List<int>`, or `Dictionary<int, long>`) automatically use bulk raw copies; collections of complex or formatted elements call each child formatter. For exact wire formats, reuse rules, and `CollectionFormatter<TCollection, TElement>` (for custom `ICollection<T>` types), see [Built-in formatters](../reference/formatters.md).

## Unity types

| Type | Notes |
| --- | --- |
| Unmanaged structs (`Vector3`, `Vector2`, `Color`, `Quaternion`, etc.) | Copied raw like other unmanaged structs. |
| Unity objects (`GameObject`, `ScriptableObject`, `Texture2D`, etc.) | Not supported. Store an ID or asset path and resolve it after loading. |
| `FixedList*`, `FixedString*` | Inline storage, no allocation or disposal needed. Can be used as elements inside other collections. |
| `NativeArray<T>`, `NativeList<T>`, `NativeSlice<T>`, `NativeReference<T>`, `NativeQueue<T>`, `NativeHashMap<K,V>`, `NativeParallelHashMap<K,V>`, `NativeHashSet<T>`, `NativeParallelHashSet<T>`, `NativeBitArray` | Must be created before both serializing and deserializing; you own disposal. Allocated native containers cannot be elements of other collections. See [Native collections](native.md). |

Other `Unity.Collections` types such as `NativeParallelMultiHashMap`, `NativeText`, `UnsafeText`, and `UnsafeList<T>` do not have built-in formatters.

## Custom types

For any other type, implement `IFormatter<T>`, attach it to a member with `[FastFormatter]`, or register it with `FormatterProvider`. See [Custom formatters](custom-formatters.md) and [FormatterProvider](../reference/provider.md).
