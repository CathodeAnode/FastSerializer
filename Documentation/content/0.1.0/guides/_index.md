---
title: Guides
weight: 20
sidebar:
    open: true
toc: false
---

## Types

{{< cards cols="2" >}}
  {{< card link="serializable-types/" title="Serializable types" icon="cube" subtitle="Choose members and layout for `[FastSerializable]` types." >}}
  {{< card link="types/" title="Supported types" icon="collection" subtitle="Check built-in formatters for C#, Unity and native types." >}}
{{< /cards >}}

## Buffers and streams

{{< cards cols="2" >}}
  {{< card link="buffer/" title="Auto-resizing buffer" icon="refresh" subtitle="Serialize into a pooled buffer and read bytes via WrittenSpan." >}}
  {{< card link="streams/" title="Streams" icon="save" subtitle="Write values continuously to a System.IO.Stream." >}}
{{< /cards >}}

## Format and platform

{{< cards cols="2" >}}
  {{< card link="custom-formatters/" title="Custom formatters" icon="beaker" subtitle="Override a member encoding or implement `IFormatter<T>`." >}}
  {{< card link="native/" title="Native collections" icon="database" subtitle="Serialize Unity native containers and fixed types." >}}
  {{< card link="burst/" title="Burst jobs" icon="chip" subtitle="Use readers, writers and formatters inside a job." >}}
{{< /cards >}}
