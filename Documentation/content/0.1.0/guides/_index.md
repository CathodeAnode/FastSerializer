---
title: Guides
weight: 20
sidebar:
    open: true
toc: false
---

## Choose and model

{{< cards cols="2" >}}
  {{< card link="choosing-an-api/" title="Choose an API" icon="adjustments" subtitle="Pick between the managed serializer, cursors, generated code and formatters." >}}
  {{< card link="models/" title="Data models" icon="cube" subtitle="Choose members and layout for `[FastSerializable]` types." >}}
  {{< card link="types/" title="Supported types" icon="collection" subtitle="Check built-in formatters for C#, Unity and native types." >}}
{{< /cards >}}

## Buffers and streams

{{< cards cols="2" >}}
  {{< card link="memory/" title="Memory reuse" icon="refresh" subtitle="Reuse buffers, destination objects and collection storage." >}}
  {{< card link="streams/" title="Streams" icon="save" subtitle="Write one value or a sequence to a System.IO.Stream." >}}
{{< /cards >}}

## Format and platform

{{< cards cols="2" >}}
  {{< card link="custom-formatters/" title="Custom formatters" icon="beaker" subtitle="Override a member encoding or implement `IFormatter<T>`." >}}
  {{< card link="native/" title="Native collections" icon="database" subtitle="Serialize Unity native containers and fixed types." >}}
  {{< card link="burst/" title="Burst jobs" icon="chip" subtitle="Use readers, writers and formatters inside a job." >}}
  {{< card link="versioning/" title="Save file compatibility" icon="clock" subtitle="Understand the binary layout and read older saves." >}}
{{< /cards >}}
