---
title: FormatterNotRegisteredException
weight: 90
---

`CathodeAnode.FastSerializer.FormatterNotRegisteredException` derives from [FastSerializerException](fast-serializer-exception.md).

It is thrown by [FormatterProvider](provider.md) when managed lookup cannot resolve a formatter for a type:

- Unsupported type, interface, abstract type, or multi-dimensional array.
- Missing element, key, or value formatter.
- Generic constraint failure for a type registered via `RegisterGeneric`.
- Allocated native container used as a collection element.

Check the declared type against [Supported types](../guides/types.md), or register a formatter through [FormatterProvider](provider.md). Catch `FormatterNotRegisteredException` before `FastSerializerException` when handling both separately.
