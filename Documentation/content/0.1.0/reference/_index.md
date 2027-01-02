---
title: API reference
weight: 30
toc: false
---

The runtime API lives in `CathodeAnode.FastSerializer`. Built-in formatters live in `CathodeAnode.FastSerializer.Formatters`.

## Core types

- [FastSerializer](fast-serializer.md): Pooled buffer serializer, streaming, and static helpers.
- [FastSerializerWriter](fast-serializer-writer.md): Sequential writer over caller-owned memory.
- [FastSerializerReader](fast-serializer-reader.md): Sequential reader over a `ReadOnlySpan<byte>`.
- [FormatterProvider](provider.md): Managed lookup, registration, and resolution order.
- [IFormatter\<T\>](i-formatter.md): Interface for all built-in, generated, and custom formatters.
- [FastSerializableAttribute](fast-serializable-attribute.md): Source-generator attribute, generated members, and blit rules.
- [FastFormatterAttribute](fast-formatter-attribute.md): Per-member formatter override attribute.
- [FastSerializerException](fast-serializer-exception.md): Format and buffer errors, plus related standard exceptions.
- [FormatterNotRegisteredException](formatter-not-registered-exception.md): Managed lookup failure exception.

## Other

- [Diagnostics](diagnostics.md): Source generator compiler errors `FSG001` to `FSG007`.
- [Built-in formatters](formatters/_index.md): One page per built-in formatter type.
