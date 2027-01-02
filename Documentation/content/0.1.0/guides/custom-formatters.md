---
title: Custom formatters
weight: 60
---

A formatter implements `IFormatter<T>`: it writes one value to a `FastSerializerWriter` and reads it back from a `FastSerializerReader`. Use a custom formatter to change the encoding of one member or to add support for a type that has no built-in formatter.

## Override one member

Add `[FastFormatter(typeof(TFormatter))]` to a serialized field or property. `TFormatter` must be a concrete value-type struct implementing `IFormatter<T>` for the member's exact declared type.

Suppose label strings must use UTF-16. `Labels` is a list, so its member formatter must be a formatter for `List<string>` that wraps the string formatter:

```csharp
using System.Collections.Generic;
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;

[FastSerializable]
public partial class DocumentData
{
    public string Title = "";

    [FastFormatter(typeof(ListFormatter<string, Utf16StringFormatter>))]
    public List<string> Labels = new List<string>();
}
```

`Title` still uses the default UTF-8 formatter. To change a single `string` field, use `[FastFormatter(typeof(Utf16StringFormatter))]` on that field.

`[FastFormatter]` is resolved at compile time:

- The formatter must be a stateless concrete struct implementing `IFormatter<T>` for the exact member type (otherwise `FSG007` is reported).
- Members with a custom formatter disable whole-struct blitting for their containing struct; see [blit eligibility](serializable-types.md#whole-struct-copies).
- Runtime registrations in `FormatterProvider` don't affect generated member formatters.

## Write a formatter

A channel index between 0 and 255 fits in one byte. This formatter keeps the model's `int` field and rejects values that would lose information:

```csharp
using System;
using CathodeAnode.FastSerializer;

public readonly struct ByteRangeFormatter : IFormatter<int>
{
    public void Serialize(ref FastSerializerWriter writer, in int value)
    {
        if (value < 0 || value > byte.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(value));

        writer.WriteUnmanaged((byte)value);
    }

    public void Deserialize(ref FastSerializerReader reader, ref int value)
    {
        value = reader.ReadUnmanaged<byte>();
    }
}

[FastSerializable]
public partial struct ChannelState
{
    [FastFormatter(typeof(ByteRangeFormatter))]
    public int ChannelIndex;
}
```

`Serialize` and `Deserialize` are the complete `IFormatter<T>` interface. Pass the reader and writer by `ref` so the caller continues at the next byte. Read exactly the bytes you wrote, including any length prefix or presence flag you add for variable-sized or nullable data. Formatters used through `[FastFormatter]` or as generic type arguments are instantiated with `default(TFormatter)` and should be stateless; validate lengths and flags on read and throw `FastSerializerException` (or another appropriate exception) for invalid data.

For more detail on cursor operations and bounds, see [FastSerializerWriter](../reference/fast-serializer-writer.md) and [FastSerializerReader](../reference/fast-serializer-reader.md). For all built-in formatters, see [Built-in formatters](../reference/formatters/_index.md).

## Register a formatter

Use `FormatterProvider.Register<T>` when managed lookups for `T` should use the same formatter instance everywhere, including elements of collections resolved through the provider. Registering `ByteRangeFormatter` for `int` would affect unrelated integers, including `int[]`, so prefer `[FastFormatter]` for one member.

```csharp
FormatterProvider.Register<string>(new Utf16StringFormatter());
```

Generated methods and Burst calls select formatters at compile time and are not affected by runtime registration. See [FormatterProvider](../reference/provider.md) for generic registration and resolution order.
