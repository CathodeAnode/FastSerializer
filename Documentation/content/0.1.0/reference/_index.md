---
title: API reference
weight: 30
toc: false
---

The runtime API lives in `CathodeAnode.FastSerializer`. Import `CathodeAnode.FastSerializer.Formatters` for the concrete formatter types.

{{< cards cols="2" >}}
  {{< card link="serializer/" title="FastSerializer" icon="database" subtitle="Pooled buffers, serialization methods and stream overloads." >}}
  {{< card link="cursors/" title="Reader and writer" icon="code" subtitle="Read and write values at a position in your own buffer." >}}
  {{< card link="generated/" title="Generated API" icon="cog" subtitle="Model attributes, generated methods and the nested formatter." >}}
  {{< card link="formatters/" title="Built-in formatters" icon="collection" subtitle="Built-in representations, constraints and storage requirements." >}}
  {{< card link="provider/" title="FormatterProvider" icon="search" subtitle="Managed lookup, registration and resolution order." >}}
  {{< card link="errors/" title="Errors and diagnostics" icon="exclamation-circle" subtitle="Runtime exceptions and compiler diagnostics FSG001 to FSG007." >}}
{{< /cards >}}
