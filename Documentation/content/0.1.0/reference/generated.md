---
title: Attributes and generated code
linkTitle: Generated API
weight: 30
---

## Attributes

`[FastSerializable]` marks a top-level `partial` class or struct for source generation. The type must be concrete, non-generic and not abstract, static, a record or a `ref struct`. Classes need a parameterless constructor, which can be private. `AllowBlit` is a writable `bool` property that defaults to `true`.

`[FastFormatter(typeof(TFormatter))]` selects a formatter for one included field or property. Its read-only `FormatterType` property returns the `System.Type` passed to the constructor. `TFormatter` must be a concrete value-type struct implementing `IFormatter<T>` for the member's exact declared type; otherwise the generator reports `FSG007`. Generated code uses `default(TFormatter)`. See [Custom formatters](../guides/custom-formatters.md).

## Generated members

For an annotated type `T`, the generator adds a nested `readonly struct Formatter` and two static methods.

| Member | Signature and behavior |
| --- | --- |
| `T.Serialize` | `public static void Serialize(ref FastSerializerWriter writer, in T? value)` for classes; `in T value` for structs. Writes one value using compile-time formatter choices. |
| `T.Deserialize` | `public static void Deserialize(ref FastSerializerReader reader, ref T? value)` for classes; `ref T value` for structs. Reads one value using compile-time formatter choices, reusing `value` where possible. |
| `T.Formatter` | `public readonly struct Formatter : IFormatter<T?>` for classes; `IFormatter<T>` for structs. Delegates to the static methods. Use it as a type argument, for example `ListFormatter<Checkpoint, Checkpoint.Formatter>`. |

The nested `Formatter` is marked `[Preserve]`. Generated methods select formatters at compile time: they honor `[FastFormatter]` and built-in type rules, and ignore runtime registrations in [FormatterProvider](provider.md). Direct generated calls therefore always use the generated layout.

## Class presence flag

A generated class writes a leading Boolean byte: `0x00` for a null reference, or `0x01` followed by its members for a present reference. The generator may batch the flag with immediately following fixed-size primitive members in one buffer reservation, but the byte layout is the same as writing them in declaration order.

On read:

- `0x00` sets the destination reference to `null` and consumes no member bytes.
- `0x01` reuses the existing instance (`value ??= new T()`) or constructs one with the parameterless constructor, then reads the members into it.

Structs have no presence flag and never allocate.

## Member order and layout

Included members are emitted in declaration order. Reordering or inserting members changes the binary layout.

- Fields are passed by `in` to their formatter on write and by `ref` directly on read.
- Properties are written from their current value. On read, the setter is called once. For non-batched members, the generator starts from the current property value and passes the local to the formatter so it can reuse existing storage.
- Consecutive fixed-size primitive and enum members are batched into one `ReserveBytes`/`ReadBytes` block using `WriteAt`/`ReadAt`. The bytes are identical to writing each member in sequence.
- For an eligible unmanaged struct with blitting enabled, the generated body is `writer.WriteUnmanaged(in value)` and `value = reader.ReadUnmanaged<T>()`. Otherwise members are emitted individually.

## Blit eligibility

The generator blits an annotated struct only when all of these hold:

- It is an unmanaged value type with at least one instance field.
- It contains no pointers, `IntPtr`/`UIntPtr`, fixed-size buffers, or native storage (including inside nested fields).
- `AllowBlit` is `true` on the struct and on every nested annotated struct.
- Every instance field is public, writable, not `[NonSerialized]`, and not a fixed-size buffer.
- Auto-property backing fields belong to a public, non-static, non-indexer property with public `get` and `set` (not `init`), without `[field: NonSerialized]` or `[FastFormatter]`.
- No member has `[FastFormatter]`.
- Nested `[FastSerializable]` structs recursively satisfy these rules.

Non-annotated unmanaged field types are copied as part of the struct layout; their private fields and padding remain part of the bytes.

## Write directly to a buffer

`Checkpoint.Serialize` and `Checkpoint.Deserialize` call the generated code directly. The static methods on `FastSerializer` use managed formatter lookup instead.

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable]
public partial struct Checkpoint
{
    public int Level;
    public int Coins;
}

public static class CheckpointBuffer
{
    public static Checkpoint RoundTrip(Checkpoint source)
    {
        FastSerializerWriter writer = new FastSerializerWriter(new byte[2 * sizeof(int)]);
        Checkpoint.Serialize(ref writer, in source);

        FastSerializerReader reader = new FastSerializerReader(writer.WrittenSpan);
        Checkpoint restored = default;
        Checkpoint.Deserialize(ref reader, ref restored);
        return restored;
    }
}
```

Generated methods use no serializer instance or registry and can run in Burst when the type and its formatter choices are Burst-compatible; see [Burst jobs](../guides/burst.md).
