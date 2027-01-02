---
title: FastSerializableAttribute
weight: 60
---

`CathodeAnode.FastSerializer.FastSerializableAttribute` marks a top-level `partial` class or struct for compile-time source generation.

## Requirements

- The type must be concrete, non-generic, `partial`, and not abstract, static, a record, or a `ref struct`.
- Classes need a parameterless constructor (which may be private).
- Compiler errors are reported as [FSG001 to FSG007](diagnostics.md).

## Properties

- `bool AllowBlit`: Defaults to `true`. Controls whether eligible unmanaged structs are copied whole instead of member by member.

## Generated members

For an annotated type `T`, the generator emits:

- `T.Serialize`: `public static void Serialize(ref FastSerializerWriter writer, in T? value)` for classes (`in T value` for structs). Writes one value using compile-time formatter choices.
- `T.Deserialize`: `public static void Deserialize(ref FastSerializerReader reader, ref T? value)` for classes (`ref T value` for structs). Reads one value using compile-time formatter choices, reusing `value` where possible.
- `T.Formatter`: `public readonly struct Formatter : IFormatter<T?>` for classes (`IFormatter<T>` for structs), marked `[Preserve]`. Delegates to the static methods so it can be used as a type argument (for example `ListFormatter<Packet, Packet.Formatter>`).

Generated methods honor [`[FastFormatter]`](fast-formatter-attribute.md) and built-in rules, and ignore runtime registrations in [FormatterProvider](provider.md).

## Class presence flag

A generated class writes a leading Boolean byte: `0x00` for `null`, or `0x01` followed by its members when present. On read, `0x00` assigns `null`; `0x01` reuses the existing instance (`value ??= new T()`) and reads the members into it. Structs have no presence flag and never allocate.

## Member order and layout

Included members are emitted in declaration order. Reordering or inserting members changes the binary layout.

- Fields are passed by `in` on write and by `ref` on read.
- Properties are written from their current value. On read, the setter is called once. For non-batched members, a local initialized from the current property value is passed to the formatter so existing storage can be reused.
- Consecutive fixed-size primitive and enum members are batched into one `ReserveBytes`/`ReadBytes` block using `WriteAt`/`ReadAt`.
- Eligible unmanaged structs with blitting enabled emit `writer.WriteUnmanaged(in value)` and `value = reader.ReadUnmanaged<T>()`.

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

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable]
public partial struct Packet
{
    public int Sequence;
    public int PayloadSize;
}

public static class PacketBuffer
{
    public static Packet RoundTrip(Packet source)
    {
        FastSerializerWriter writer = new FastSerializerWriter(new byte[2 * sizeof(int)]);
        Packet.Serialize(ref writer, in source);

        FastSerializerReader reader = new FastSerializerReader(writer.WrittenSpan);
        Packet restored = default;
        Packet.Deserialize(ref reader, ref restored);
        return restored;
    }
}
```

Generated methods can run inside Burst when the type and its formatter choices are Burst-compatible; see [Burst jobs](../guides/burst.md).
