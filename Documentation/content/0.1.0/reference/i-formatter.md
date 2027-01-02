---
title: IFormatter<T>
weight: 50
---

`CathodeAnode.FastSerializer.IFormatter<T>` is the interface implemented by all built-in, generated, and custom formatters.

## Methods

- `void Serialize(ref FastSerializerWriter writer, in T value)`: Writes one value and advances `writer`.
- `void Deserialize(ref FastSerializerReader reader, ref T value)`: Reads one value and advances `reader`, reusing `value` when possible.

Formatters used through [`[FastFormatter]`](fast-formatter-attribute.md) or as generic type arguments are instantiated with `default(TFormatter)`, so they must be stateless value types (`struct` or `readonly struct`).

See [Custom formatters](../guides/custom-formatters.md) for a complete implementation example and [Built-in formatters](formatters/_index.md) for the provided implementations.
