---
title: Getting started
weight: 20
---

Add `[FastSerializable]` to a top-level `partial` type and serialize it with a `FastSerializer` instance. The source generator adds the serialization methods when Unity compiles the scripts.

## Save and load a model

```csharp
using CathodeAnode.FastSerializer;
using UnityEngine;

[FastSerializable]
public partial class PlayerSave
{
    public string Name = "";
    public int Level;
}

public sealed class SaveExample : MonoBehaviour
{
    private void Start()
    {
        PlayerSave player = new PlayerSave { Name = "Ada", Level = 7 };

        using FastSerializer serializer = new FastSerializer();
        byte[] bytes = serializer.SerializeToArray(player);
        PlayerSave restored = serializer.Deserialize<PlayerSave>(bytes);

        Debug.Log($"{restored.Name} reached level {restored.Level}");
    }
}
```

`SerializeToArray` returns a `byte[]` that you own; it remains valid after the serializer is disposed. `Serialize` returns a `ReadOnlySpan<byte>` that borrows the serializer's buffer and must be used before the next operation. See [Memory reuse](../guides/memory.md).

## Save to a file

`File.WriteAllBytes` and `File.ReadAllBytes` work with the serialized data. In Unity, combine a filename with `Application.persistentDataPath`.

```csharp
using System.IO;
using CathodeAnode.FastSerializer;

public static class SaveFile
{
    public static void Write<T>(string path, T value)
    {
        using FastSerializer serializer = new FastSerializer();
        File.WriteAllBytes(path, serializer.SerializeToArray(value));
    }

    public static T Read<T>(string path)
    {
        using FastSerializer serializer = new FastSerializer();
        return serializer.Deserialize<T>(File.ReadAllBytes(path));
    }
}
```

Use `SaveFile.Write(path, player)` and `SaveFile.Read<PlayerSave>(path)`. The bytes contain no type names or member names, so a reader needs the same model layout. If the model can change between releases, [version the format](../guides/versioning.md) from the first release.

## Next steps

- [Choose an API](../guides/choosing-an-api.md) for managed code, custom layouts and Burst jobs.
- [Define a model](../guides/models.md) and check [supported types](../guides/types.md).
- [Write to a stream](../guides/streams.md) or [use native collections](../guides/native.md).
