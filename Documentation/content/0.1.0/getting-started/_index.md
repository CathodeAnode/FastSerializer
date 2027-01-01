---
title: Getting started
weight: 10
sidebar:
    open: true
toc: false
---

{{< cards cols="2" >}}
  {{< card link="installation/" title="Installation" icon="download" subtitle="Install through Package Manager or use a local copy." >}}
  {{< card link="quick-start/" title="Quick start" icon="play" subtitle="Save and load a model in C#." >}}
{{< /cards >}}

## How the pieces fit

A formatter knows how to write and read one type. `FastSerializerWriter` and `FastSerializerReader` track a position in a byte buffer. `FastSerializer` combines a pooled buffer with managed formatter lookup, while `[FastSerializable]` generates a formatter for your own models at compile time.

- [Install](installation.md) the package.
- [Round-trip a model](quick-start.md) and write it to disk.
- [Choose an API](../guides/choosing-an-api.md) or review [supported types](../guides/types.md).
