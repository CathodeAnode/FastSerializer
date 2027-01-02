---
title: Serializable types
weight: 20
---

Mark a top-level `partial` class or struct with `[FastSerializable]` to generate serialization code for it. The generator creates a formatter for the type when Unity compiles the assembly.

```csharp
using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer;

[FastSerializable]
public partial struct SessionData
{
    public List<int> Ids = new List<int>();
    public int ActiveIndex { get; set; }

    [NonSerialized] public bool IsDirty;
    [field: NonSerialized] public bool IsCached { get; set; }
}
```

Every member is serialized except:
- Members marked with the `[NonSerialized]` attribute.
- `readonly` members.
- `private` members.
- `protected` members.
- `internal` members.

If a struct contains an unserialized member, it will not be blittable. Classes are already not blittable because of their runtime nullability and reference-type memory layout.

> [!NOTE]
> Prefer `struct` over `class`. Classes always write a 1-byte flag to indicate null and isn't blittable.

> [!WARNING]
> Classes require a parameterless constructor (which can be `private`). Otherwise, compilation fails with `FSG004`. If no explicit constructors are declared, a default parameterless constructor is already provided.

## Blitting

Blitting a struct only performs a single copy, which makes it much faster. However, it also copies padding, making the output less compact.

The `[FastSerializable]` attribute has an `AllowBlit` parameter, which defaults to `true`. Even when set to `true`, a type is only blitted if it is eligible:

- Must be an unmanaged struct
- Every field must be serialized (see above)
- Must not contain pointers (including native collections such as `NativeArray<T>`)

Because of the padding, there's also no guarantee that the serialized values can be read on another computer. If that matters to you, explicitly disable blitting:

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable(AllowBlit = false)]
public partial struct RecordHeader
{
    public int Id;
    public bool Active;
}
```
