---
title: Exceptions and diagnostics
linkTitle: Errors and diagnostics
weight: 60
---

## Runtime exceptions

| Exception | Thrown when |
| --- | --- |
| `FormatterNotRegisteredException` | Managed lookup cannot resolve a formatter for a type: unsupported type, interface or abstract type, multi-dimensional array, missing element/key/value formatter, uncreated generic constraint failure or allocated native container used as a collection element. It derives from `FastSerializerException`. |
| `FastSerializerException` | Binary format or buffer failures: truncated input, invalid or negative serialized length, duplicate dictionary keys or null formatted dictionary key, duplicate set elements, `NativeArray`/`NativeSlice` length mismatch, fixed-list count above capacity, fixed buffer too small, or maximum buffer/list length exceeded. It is also the base class of `FormatterNotRegisteredException`. |
| `ArgumentNullException` | Null array passed to `ArrayFormatter` or `CollectionFormatter`, null stream, null `values` sequence in `SerializeStream`, null formatter in `Register`, or null type arguments in `RegisterGeneric`. |
| `ArgumentOutOfRangeException` | Invalid `FastSerializer` constructor `initialCapacity`, negative byte count passed to `ReserveBytes` or `ReadBytes`, or a negative collection count passed to `CollectionFormatter` serialization. |
| `ArgumentException` | Non-writable stream, uncreated source list passed to `SerializeStream`, or invalid open generic definitions passed to `RegisterGeneric`. |
| `InvalidOperationException` | Uncreated destination for a native formatter, uncreated list passed to `FastSerializerWriter(NativeList<byte>)`, or a reentrant write/clear/dispose on a serializer that is already writing. |
| `ObjectDisposedException` | Calling `Serialize`, `Write`, `SerializeStream`, `Deserialize` or `Clear` on a disposed `FastSerializer`. Repeated disposal is safe. |
| `NotSupportedException` | A destination passed to `CollectionFormatter` cannot clear or add elements. |

`FastSerializerException` is the base class of `FormatterNotRegisteredException`. Catch the derived exception first if you handle the two cases separately. For unsupported types, check the declared type and its element, key and value types against [supported types](../guides/types.md), or register a formatter as described in [FormatterProvider](provider.md).

A failed read can advance the reader and partially update the destination. Some built-in formatters, including formatted arrays and lists, allocate from the encoded count before validating all elements, so a byte limit alone does not bound memory use for untrusted input. Validate lengths against your own limits and avoid loading into live game state when a partial update would matter. See [Memory reuse](../guides/memory.md) and [Reader and writer](cursors.md).

## Source generator diagnostics

The package reports these errors in the Unity Console while compiling [annotated models](../guides/models.md). All are compiler errors.

| Code | Cause and fix |
| --- | --- |
| FSG001 | The type lacks `partial`. Add `partial` to every declaration. |
| FSG002 | The named member has an unsupported type or a public `init`-only setter. Use a supported type, supply a [member formatter](../guides/custom-formatters.md#override-one-member), or exclude the member; use `set` instead of `init`. |
| FSG003 | The model is nested inside another type. Move the declaration to the top level. |
| FSG004 | The class has no parameterless constructor. Add one, which may be private. |
| FSG005 | The annotated type is generic. Use a concrete model or implement a formatter for the generic type. |
| FSG006 | The declaration is abstract, static, a record or a `ref struct`. Use a concrete class or an ordinary struct. |
| FSG007 | The member's formatter must be a concrete value-type struct implementing `IFormatter<T>` for the exact member type. For a collection member, [wrap the element formatter in a collection formatter](../guides/custom-formatters.md#override-one-member), for example `ListFormatter<string, Utf16StringFormatter>`. |
