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
public partial class SessionData
{
    public List<int> Ids = new List<int>();
    public int ActiveIndex { get; set; }

    [NonSerialized] public bool IsDirty;
    [field: NonSerialized] public bool IsCached { get; set; }
}
```

`Ids` and `ActiveIndex` are serialized. Loading into an existing object overwrites those members and leaves `IsDirty` and `IsCached` unchanged.

## Included members

The generator serializes public, writable instance members declared on the type itself, in declaration order:

- Public fields that are neither `readonly` nor `static`.
- Public, non-indexer properties with a public `get` and a public `set`.
- Exclude a field with `[NonSerialized]`. On an auto-property, apply it to the backing field with `[field: NonSerialized]`.
- Inherited members, non-public members, static members, `readonly` fields, indexers, and properties without both a public getter and a public setter are ignored.
- Properties with a public `init`-only setter are not supported and report `FSG002`; use `set`.

Each serialized member needs a [supported type](types.md) or a `[FastFormatter]` [custom formatter](custom-formatters.md). Unsupported member types or invalid formatters fail to compile; see [Diagnostics](../reference/diagnostics.md).

Properties are written from their current value. On read, the generated code deserializes into a local initialized from the current property value, then calls the setter once. Avoid side effects in getters and setters of serialized properties.

{{< callout type="important" >}}
Members are emitted in declaration order. Reordering, inserting or removing a member changes the binary layout and breaks compatibility with existing payloads.
{{< /callout >}}

## Classes and structs

Models must be top-level, non-generic, `partial`, and not abstract, static, a record or a `ref struct`.

A **class** must be concrete and have a parameterless constructor. The constructor may be private; the implicit default constructor works. A class is nullable:

- Writing `null` emits one `false` byte (`0x00`) and no member data.
- Writing a present instance emits `true` (`0x01`) followed by its members.
- Reading a `false` flag assigns `null`. Reading `true` reuses the existing instance or creates one with the parameterless constructor, then reads the members into it.

A **struct** is a value and has no presence flag. It does not need a parameterless constructor.

See [FastSerializableAttribute](../reference/fast-serializable-attribute.md) for the generated method signatures.

## Whole-struct copies

For an eligible unmanaged struct with `AllowBlit = true` (the default), the generated serializer copies the whole struct in one call, including padding bytes. Set `AllowBlit = false` to serialize members individually instead:

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable(AllowBlit = false)]
public partial struct RecordHeader
{
    public int Id;
    public bool Active;
}
```

Blitting is automatically disabled when a struct contains pointers, native storage, excluded fields (private, `readonly`, or `[NonSerialized]`), or members with `[FastFormatter]`.

{{< callout type="warning" >}}
`AllowBlit = false` is recursive: if an outer annotated struct contains `RecordHeader`, the outer struct is serialized member by member too.
{{< /callout >}}

See [blit eligibility](../reference/fast-serializable-attribute.md#blit-eligibility) for the exact rules.

## References and cycles

Object identity is not encoded. If two members reference the same object, its contents are written twice, and loading into a new model creates two separate objects. Reference cycles are not supported and recurse without limit. Store an ID for each referenced object and reconnect references after loading.

See [FastSerializableAttribute](../reference/fast-serializable-attribute.md) for the generated methods and rules.
