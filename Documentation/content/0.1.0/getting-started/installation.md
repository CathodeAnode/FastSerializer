---
title: Installation
weight: 10
---

FastSerializer requires Unity **6000.3.31f1** or newer. The package declares **Unity Collections 2.4.1** as a dependency, which Package Manager resolves automatically.

## Package Manager

1. Open **Window > Package Management > Package Manager**.
2. Click **+** and choose **Add package from git URL**.
3. Enter the URL and choose **Add**:

```text
https://github.com/CathodeAnode/FastSerializer.git?path=Assets/FastSerializer#upm
```

## Local copy

Copy the `Assets/FastSerializer` directory into your project at `Packages/com.cathodeanode.fastserializer`. Include the `Analyzers` folder, the generator DLL, and their `.meta` files so Unity loads the source generator.

In your project, create a folder called `com.cathodeanode.fastserializer` inside `Packages`. Then, copy the contents of `Assets/FastSerialzer` into the newly created folder.

## Assembly definitions

Scripts in the default Unity assembly need no assembly definition changes. If your scripts use an assembly definition, add `CathodeAnode.FastSerializer` to its **Assembly References**. The runtime assembly references `Unity.Collections` and `Unity.Burst`; add `Unity.Collections` to your own assembly definition when your scripts use native collection types directly.
