---
title: Choose an API
weight: 10
---

With default formatters, all entry points write the same bytes for the same declared type. They differ in who chooses the formatter and who owns the buffer.

| If you are... | Use | Formatter selection | Buffer |
| --- | --- | --- | --- |
| Serializing game data, saves or snapshots in managed code | `FastSerializer` instance methods: `Serialize`, `SerializeToArray`, `Deserialize`, `Write`, `SerializeStream` | Managed lookup through [FormatterProvider](../reference/provider.md) | Serializer's pooled buffer, or a stream |
| Writing a custom layout or mixing raw fields with formatted values | [`FastSerializerWriter` / `FastSerializerReader`](../reference/cursors.md) with `FastSerializer.Serialize` / `Deserialize` | Managed lookup through `FormatterProvider` | Caller-owned buffer, native list or source bytes |
| Calling a generated model directly | `T.Serialize`, `T.Deserialize`, `T.Formatter` | Compile-time choices generated per model | Caller-owned cursor |
| Changing the encoding of one model member | `[FastFormatter(typeof(TFormatter))]` | Compile-time concrete formatter for that member | Generated method's cursor |
| Using FastSerializer inside a Burst job | Concrete formatter structs or generated methods on Burst-compatible types | Compile-time direct calls; no registry | Caller-owned native memory |
| Overriding managed formatter selection globally | `FormatterProvider.Register<T>` or `RegisterGeneric` | Registry override for managed lookups | Managed `FastSerializer` methods |

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable]
public partial class PlayerSave
{
    public int Level;
}

public static class SaveExamples
{
    public static void Write(PlayerSave player)
    {
        // 1. Managed lookup with a pooled buffer.
        using FastSerializer serializer = new FastSerializer();
        byte[] bytes = serializer.SerializeToArray(player);

        // 2. Caller-owned buffer, still using managed lookup.
        byte[] buffer = new byte[16];
        FastSerializerWriter writer = new FastSerializerWriter(buffer);
        FastSerializer.Serialize(ref writer, in player);

        // 3. Direct generated call: no FastSerializer or FormatterProvider lookup.
        writer = new FastSerializerWriter(buffer);
        PlayerSave.Serialize(ref writer, in player);
    }
}
```

## Managed serializer

`FastSerializer` is the shortest path for game code. It rents a pooled buffer, selects formatters by the declared generic type, and exposes in-memory and stream methods. Use one instance per concurrent operation. See [FastSerializer](../reference/serializer.md).

## Caller-owned buffers

Use `FastSerializerWriter` and `FastSerializerReader` when the bytes are part of a larger format, when you need exact control over the lifetime of the buffer, or when you are writing to a `NativeList<byte>`. The static `FastSerializer.Serialize` and `Deserialize` methods still use managed formatter lookup. See [Reader and writer](../reference/cursors.md).

## Generated code and formatter structs

Generated `T.Serialize`, `T.Deserialize` and `T.Formatter` call their formatters directly. They do not consult `FormatterProvider`, so runtime registrations do not change their layout. Concrete formatter structs such as `ArrayFormatter<T>`, `NativeListFormatter<T>` or your own `IFormatter<T>` are also called directly. This is the path for Burst jobs. See [Generated API](../reference/generated.md) and [Burst jobs](burst.md).

## Registry overrides

`FormatterProvider.Register<T>` replaces managed lookup for a type, including when that type is an element or value inside another managed collection. Prefer `[FastFormatter]` for one model member: registering `int`, for example, affects every managed `int` lookup. See [Custom formatters](custom-formatters.md) and [FormatterProvider](../reference/provider.md).
