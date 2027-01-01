---
title: FormatterProvider
weight: 50
---

`FormatterProvider` is the static managed registry used by the instance and static methods of [`FastSerializer`](serializer.md). Registrations are process-wide and affect later lookups, including cached collection formatters. They do not affect generated methods called directly or code inside Burst jobs.

## Register a type

`FormatterProvider.Register<T>(IFormatter<T> formatter)` stores the supplied formatter instance for `T` and replaces any earlier exact registration. It increments the registry version so cached choices, including collections containing `T`, are rebuilt on their next lookup. A null formatter throws `ArgumentNullException`.

```csharp
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;

FormatterProvider.Register<string>(new Utf16StringFormatter());
```

After this call, managed lookups such as `serializer.Serialize("Ada")` and `serializer.Serialize(new List<string> { "Ada" })` use UTF-16. A generated model's `string` field still uses UTF-8 unless the field has `[FastFormatter(typeof(Utf16StringFormatter))]`; generated code selects formatters at compile time.

## Register a generic type

`FormatterProvider.RegisterGeneric(Type genericTypeDefinition, Type formatterTypeDefinition)` registers an open generic formatter. Both arguments must be open generic type definitions with the same number of type parameters. Null arguments throw `ArgumentNullException`; mismatched or non-generic definitions throw `ArgumentException`. The formatter type must be concrete, must implement `IFormatter<T>` for the registered generic type, must be constructible without arguments, and its constraints must hold for each requested closed type. If a closed type does not satisfy the formatter's constraints, lookup for that type fails with `FormatterNotRegisteredException`.

```csharp
FormatterProvider.RegisterGeneric(typeof(Box<>), typeof(BoxFormatter<>));
```

`RegisterGeneric` also increments the registry version and replaces an earlier registration for the same open generic definition.

## Resolve a formatter

`IFormatter<T> Get<T>()` returns the cached formatter for `T` or resolves one. Exact registrations return the stored instance. Other formatters are created with `Activator.CreateInstance` and cached until a registration changes the registry version. Resolution uses this order:

1. An exact registration from `Register<T>`.
2. The generated nested `Formatter` when `T` is marked `[FastSerializable]`.
3. A one-dimensional zero-based array formatter for `T[]`, resolving the element formatter.
4. A registered open generic formatter for `T`'s generic type definition.
5. A built-in formatter for the type definition: `string`, `Nullable<T>`, `ArraySegment<T>`, `Memory<T>`, `ReadOnlyMemory<T>`, managed collections and native containers.
6. For any other eligible unmanaged value: Unity `FixedList*` and `FixedString*` types in the `Unity.Collections` assembly use `FixedListFormatter<,>` through `INativeList<T>`; any other unmanaged value without pointers or native storage uses `UnmanagedFormatter<T>`.

Resolution fails with [`FormatterNotRegisteredException`](errors.md#runtime-exceptions) when no formatter is found, when an interface or abstract type is requested directly, when a required child formatter is missing, or when a collection element is an allocated native container. Multi-dimensional arrays are not supported.

When resolving a built-in collection, each element, key and value is resolved first. Exact registrations for children are used through an internal wrapper that calls the current registered instance at use time. If every child resolves to `UnmanagedFormatter<T>` and the collection has a bulk raw variant, that raw variant is chosen; otherwise the generic formatter is constructed. Registering an element replaces cached raw choices for collections containing it.

Generated methods and direct formatter calls bypass `FormatterProvider`, so runtime registrations never change their byte layout or Burst behavior. The registry uses reflection and closed generic construction; test the exact generic types you use in IL2CPP builds. See [Custom formatters](../guides/custom-formatters.md) and [Burst jobs](../guides/burst.md).
