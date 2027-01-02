---
title: FastFormatterAttribute
weight: 70
---

`CathodeAnode.FastSerializer.FastFormatterAttribute` selects a concrete formatter struct for one included field or property of a [`[FastSerializable]`](fast-serializable-attribute.md) type.

## Constructor

- `FastFormatterAttribute(Type formatterType)`: `formatterType` must be a concrete value-type struct implementing [`IFormatter<T>`](i-formatter.md) for the member's exact declared type; otherwise the generator reports [`FSG007`](diagnostics.md).

## Properties

- `Type FormatterType`: Read-only property returning the `System.Type` passed to the constructor.

Generated code instantiates `default(TFormatter)` at compile time, and ignores runtime registrations in [FormatterProvider](provider.md). See [Custom formatters](../guides/custom-formatters.md#override-one-member) for usage examples.
