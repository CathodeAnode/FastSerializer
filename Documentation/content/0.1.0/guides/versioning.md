---
title: Save file compatibility
linkTitle: Save file compatibility
weight: 90
---

FastSerializer writes values sequentially with no type tags, member names or schema version. The bytes depend on the declared types, formatters, member order and struct layout. Keep a format version in your data when older saves must remain readable.

## Binary layout

The generator emits included members in declaration order. Reordering, inserting, removing or changing the type of a member changes every following byte; a reader for the new layout can misinterpret an old file without failing immediately.

A generated class starts with a one-byte Boolean presence flag: `0x00` for `null`, or `0x01` followed by the members when present. Structs have no flag. Numeric values and eligible raw types use native byte order and layout.

For example, a class with `string Name` followed by `int Level` serializes `"Ada"` and `7` to 12 bytes on a little-endian machine with the default formatters:

| Byte offset | Hex bytes | Meaning |
| --- | --- | --- |
| 0 | `01` | Object is present |
| 1 | `03 00 00 00` | UTF-8 byte count (3) |
| 5 | `41 64 61` | UTF-8 text `Ada` |
| 8 | `07 00 00 00` | `Int32` value 7 |

A null object writes only `00`.

## Struct padding

By default, eligible unmanaged structs are copied whole, including padding bytes. A struct with an `int` and a `bool` may occupy eight bytes when padding aligns the fields, while writing the members individually uses four bytes plus one byte. The exact size and padding depend on the runtime and platform.

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable(AllowBlit = false)]
public partial struct ItemState
{
    public int Id;
    public bool Equipped;
}
```

`AllowBlit` defaults to `true`. Setting it to `false` forces member-by-member serialization so padding is not written. This setting is recursive: if an outer annotated struct contains `ItemState`, the outer struct is not blitted either, regardless of its own `AllowBlit` value. Excluded fields (private, `readonly`, `[NonSerialized]`, or `[field: NonSerialized]` on an auto-property) and members with `[FastFormatter]` also prevent whole-struct copies. See [blit eligibility](models.md#whole-struct-copies).

Member-by-member serialization still writes each member in its own representation: raw unmanaged fields and numbers keep their native layout, padding and byte order.

## Read an older save

Give your save format its own version number, independent of the FastSerializer package version. The writer below always writes version 2. The reader accepts both layouts and gives version 1 players zero coins.

```csharp
using System;
using System.IO;
using CathodeAnode.FastSerializer;

public static class ProgressFile
{
    public static byte[] Save(int level, int coins)
    {
        byte[] bytes = new byte[1 + 2 * sizeof(int)];
        FastSerializerWriter writer = new FastSerializerWriter(bytes);
        writer.WriteUnmanaged((byte)2);
        writer.WriteUnmanaged(level);
        writer.WriteUnmanaged(coins);
        return bytes;
    }

    public static (int Level, int Coins) Load(ReadOnlySpan<byte> bytes)
    {
        FastSerializerReader reader = new FastSerializerReader(bytes);
        byte version = reader.ReadUnmanaged<byte>();
        if (version != 1 && version != 2)
            throw new InvalidDataException("Unknown save version.");

        int level = reader.ReadUnmanaged<int>();
        int coins = version == 2 ? reader.ReadUnmanaged<int>() : 0;
        if (reader.Remaining != 0)
            throw new InvalidDataException("Unexpected trailing bytes.");

        return (level, coins);
    }
}
```

For generated models, keep a separate type for each old layout. Read the version first, call the matching type's generated `Deserialize`, then copy the old fields into the current model. Do not reuse one model type for incompatible layouts. Keep a sample file from every supported release and test it against the current readers.
