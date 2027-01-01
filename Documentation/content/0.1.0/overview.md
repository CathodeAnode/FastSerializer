---
title: FastSerializer for Unity
linkTitle: Overview
weight: 1
url: /:section/
breadcrumbs: false
toc: false
---

FastSerializer is a binary serializer for Unity. It generates formatters for `[FastSerializable]` models at compile time, reuses a pooled buffer in managed game code, and provides Burst-compatible reader, writer and formatter types for jobs and native collections.

{{< cards cols="2" >}}
  {{< card link="getting-started/installation/" title="Installation" icon="download" subtitle="Add the package through Package Manager or copy it locally." >}}
  {{< card link="getting-started/quick-start/" title="Quick start" icon="play" subtitle="Define a struct, serialize it, and deserialize it back in C#." >}}
  {{< card link="guides/" title="Guides" icon="book-open" subtitle="Models, supported types, buffers, streams, native data and Burst." >}}
  {{< card link="reference/" title="API reference" icon="code" subtitle="Serializers, cursors, generated API, formatters and errors." >}}
{{< /cards >}}

## Round-trip a model

Mark a top-level `partial` class or struct with `[FastSerializable]`. The source generator emits a formatter that writes its included members. `FastSerializer` selects that formatter and manages the buffer.

```csharp
using CathodeAnode.FastSerializer;

[FastSerializable]
public partial class PlayerSave
{
    public string Name = "";
    public int Level;
}

public static class Example
{
    public static PlayerSave RoundTrip()
    {
        using FastSerializer serializer = new FastSerializer();
        byte[] bytes = serializer.SerializeToArray(new PlayerSave { Name = "Ada", Level = 7 });
        return serializer.Deserialize<PlayerSave>(bytes);
    }
}
```

`SerializeToArray` returns an independent `byte[]`. `Serialize` returns a `ReadOnlySpan<byte>` borrowed from the serializer's buffer. The bytes contain no type or member names; [version your save format](guides/versioning.md) before changing a model.

## Which serialization API should I use?

| Goal | Use | Details |
| --- | --- | --- |
| Serialize and deserialize models or supported collections in managed code | `FastSerializer` instance methods: `Serialize`, `SerializeToArray`, `Deserialize`, `Write`, `SerializeStream` | Uses [FormatterProvider](reference/provider.md) and a pooled buffer. |
| Write or read a custom binary layout in managed code | `FastSerializerWriter` / `FastSerializerReader` with `FastSerializer.Serialize` / `Deserialize` | Caller owns the storage; [managed formatter lookup](reference/cursors.md). |
| Call generated code directly or select member formatters at compile time | `T.Serialize`, `T.Deserialize`, `T.Formatter`, `[FastFormatter]` | No runtime lookup; [generated API](reference/generated.md). |
| Use readers, writers and formatters inside a Burst job | Concrete formatter structs or generated methods on Burst-compatible types | Keep `FastSerializer` and `FormatterProvider` out of the job; see [Burst jobs](guides/burst.md). |
| Override managed formatter selection for a type or open generic | `FormatterProvider.Register<T>` or `RegisterGeneric` | Affects managed lookup only; generated code ignores it. See [FormatterProvider](reference/provider.md). |

Start with [Choose an API](guides/choosing-an-api.md) if you are deciding where FastSerializer fits in your project.

Version 0.1.0 · [Changelog](https://github.com/CathodeAnode/FastSerializer/blob/main/CHANGELOG.md) · [License](https://github.com/CathodeAnode/FastSerializer/blob/main/LICENSE)
