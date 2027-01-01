---
title: Data models
weight: 20
---

Mark a top-level `partial` class or struct with `[FastSerializable]` to generate serialization code for it. The generator creates a formatter for the type when Unity compiles the assembly.

```csharp
using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer;

[FastSerializable]
public partial class InventorySave
{
    public List<int> ItemIds = new List<int>();
    public int SelectedSlot { get; set; }

    [NonSerialized] public bool IsDirty;
    [field: NonSerialized] public bool IsOpen { get; set; }
}
```

`ItemIds` and `SelectedSlot` are serialized. Loading into an existing object overwrites those members and leaves `IsDirty` and `IsOpen` unchanged.

## Included members

The generator serializes public, writable instance members declared on the type itself, in declaration order:

- Public fields that are neither `readonly` nor `static`.
- Public, non-indexer properties with a public `get` and a public `set`.
- Exclude a field with `[NonSerialized]`. On an auto-property, apply it to the backing field with `[field: NonSerialized]`.
- Inherited members, non-public members, static members, `readonly` fields, indexers, and properties without both a public getter and a public setter are ignored.
- Properties with a public `init`-only setter are not supported and report `FSG002`; use `set`.

Each serialized member needs a [supported type](types.md) or a `[FastFormatter]` [custom formatter](custom-formatters.md). Unsupported member types report `FSG002`; an invalid member formatter reports `FSG007`. See [diagnostics](../reference/errors.md#source-generator-diagnostics).

Properties are written from their current value. On read, the generated code deserializes into a local initialized from the current property value, then calls the setter once. Avoid side effects in getters and setters of serialized properties.

{{< callout type="important" >}}
Members are emitted in declaration order. Reordering, inserting or removing a member changes the binary layout and breaks existing saves.
{{< /callout >}}

[Version your format](versioning.md) before changing a model.

## Classes and structs

Models must be top-level, non-generic, `partial`, and not abstract, static, a record or a `ref struct`.

A **class** must be concrete and have a parameterless constructor. The constructor may be private; the implicit default constructor works. A class is nullable:

- Writing `null` emits one `false` byte (`0x00`) and no member data.
- Writing a present instance emits `true` (`0x01`) followed by its members.
- Reading a `false` flag assigns `null`. Reading `true` reuses the existing instance or creates one with the parameterless constructor, then reads the members into it.

A **struct** is a value and has no presence flag. It does not need a parameterless constructor.

See [Generated API](../reference/generated.md) for the generated method signatures.

## Whole-struct copies

For an eligible unmanaged struct with `AllowBlit = true` (the default), the generated serializer copies the whole struct in one call and reads it the same way. The copy includes padding bytes and follows the runtime's struct layout. Set `AllowBlit = false` to serialize members individually instead:

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable(AllowBlit = false)]
public partial struct ItemState
{
    public int Id;
    public bool Equipped;
}
```

The generator blits an annotated struct only when all of these hold:

- It is an unmanaged value type with at least one instance field.
- It contains no pointers, `IntPtr`/`UIntPtr`, fixed-size buffers or native storage, including native storage inside nested fields.
- `AllowBlit` is `true` on the struct and on every nested annotated struct.
- Every instance field is public, writable, not `[NonSerialized]` and not a fixed-size buffer.
- Auto-property backing fields belong to a public, non-static, non-indexer property with public `get` and `set` (not `init`), without `[field: NonSerialized]` or `[FastFormatter]`.
- No member has `[FastFormatter]`.
- Nested `[FastSerializable]` structs recursively satisfy these rules.

Non-annotated unmanaged field types are copied as part of the struct layout; their private fields and padding remain part of the bytes.

{{< callout type="warning" >}}
`AllowBlit = false` is recursive. If an annotated struct contains another annotated struct that sets `AllowBlit = false`, the containing struct is also serialized member by member. Fields excluded from serialization by visibility, `readonly`, `[NonSerialized]` or `[field: NonSerialized]`, and members with `[FastFormatter]`, also prevent whole-struct copies.
{{< /callout >}}

See [struct padding](versioning.md#struct-padding) for the format implications.

## References and cycles

Object identity is not encoded. If two members reference the same object, its contents are written twice, and loading into a new model creates two separate objects. Reference cycles are not supported and recurse without limit. Store an ID for each referenced object and reconnect references after loading.

See [blit eligibility](#whole-struct-copies), [Save file compatibility](versioning.md) and the [generated API reference](../reference/generated.md).
