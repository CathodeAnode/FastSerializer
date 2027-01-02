---
title: Diagnostics
weight: 100
---

The source generator reports these compiler errors in the Unity Console while compiling [`[FastSerializable]`](fast-serializable-attribute.md) models.

- `FSG001`: The type lacks `partial`. Add `partial` to every declaration.
- `FSG002`: The named member has an unsupported type or a public `init`-only setter. Use a supported type, supply a [member formatter](../guides/custom-formatters.md#override-one-member), or exclude the member; use `set` instead of `init`.
- `FSG003`: The model is nested inside another type. Move the declaration to the top level.
- `FSG004`: The class has no parameterless constructor. Add one, which may be private.
- `FSG005`: The annotated type is generic. Use a concrete model or implement a formatter for the generic type.
- `FSG006`: The declaration is abstract, static, a record or a `ref struct`. Use a concrete class or an ordinary struct.
- `FSG007`: The member's formatter must be a concrete value-type struct implementing [`IFormatter<T>`](i-formatter.md) for the exact member type. For a collection member, [wrap the element formatter in a collection formatter](../guides/custom-formatters.md#override-one-member), for example `ListFormatter<string, Utf16StringFormatter>`.
