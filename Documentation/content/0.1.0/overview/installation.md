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
https://github.com/CathodeAnode/FastSerializer.git#upm
```

The URL above installs the latest release. To install a specific version, replace `upm` at the end of the URL with `upm-v<version>`:

```text
https://github.com/CathodeAnode/FastSerializer.git#upm-v0.1.0
```

## Local copy

If you cannot use the Git URL, clone the `upm` branch:

```sh
git clone --branch upm --depth 1 https://github.com/CathodeAnode/FastSerializer.git
```

Then copy its contents to your Unity project's `Packages/com.cathodeanode.fastserializer` (you'll need to create the `com.cathodeanode.fastserializer` folder).
