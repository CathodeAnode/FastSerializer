using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace CathodeAnode.FastSerializer.Generator
{
    internal sealed class TypeClassifier
    {
        private const string Formatters = "global::CathodeAnode.FastSerializer.Formatters";
        private const string NativeContainer = "Unity.Collections.LowLevel.Unsafe.NativeContainerAttribute";
        private readonly INamedTypeSymbol? _nativeList;
        private readonly INamedTypeSymbol? _nativeDisposable;
        private readonly Dictionary<INamedTypeSymbol, (string Formatter, string? Bulk)> _builtIns =
            new(SymbolEqualityComparer.Default);

        public TypeClassifier(Compilation compilation)
        {
            _nativeList = compilation.GetTypeByMetadataName("Unity.Collections.INativeList`1");
            _nativeDisposable = compilation.GetTypeByMetadataName("Unity.Collections.INativeDisposable");
            INamedTypeSymbol? registration = compilation.GetTypeByMetadataName("CathodeAnode.FastSerializer.BuiltInFormatterAttribute");
            if (registration is null)
            {
                return;
            }

            foreach (AttributeData attribute in registration.ContainingAssembly.GetAttributes())
            {
                if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, registration))
                {
                    continue;
                }

                ImmutableArray<TypedConstant> arguments = attribute.ConstructorArguments;
                INamedTypeSymbol target = (INamedTypeSymbol)arguments[0].Value!;
                INamedTypeSymbol formatter = (INamedTypeSymbol)arguments[1].Value!;
                INamedTypeSymbol? bulk = (INamedTypeSymbol?)arguments[2].Value;
                _builtIns.Add(target.OriginalDefinition, (formatter.Name, bulk?.Name));
            }
        }

        public string? GetReceiver(ITypeSymbol type)
        {
            if (HasAttribute(type, FastSerializableGenerator.AttributeName))
            {
                return FullName(type);
            }

            string? formatter = GetFormatterType(type, out _);
            return formatter is null ? null : $"default({formatter})";
        }

        private string? GetFormatterType(ITypeSymbol type, out bool raw)
        {
            raw = false;
            if (type is IArrayTypeSymbol array && array.IsSZArray)
            {
                return Bind(_builtIns[array.BaseType!], new[] { array.ElementType });
            }

            if (type is not INamedTypeSymbol named || named.IsRefLikeType || named.IsAbstract)
            {
                return null;
            }

            if (HasAttribute(named, FastSerializableGenerator.AttributeName))
            {
                return FullName(named) + ".Formatter";
            }

            if (_builtIns.TryGetValue(named.OriginalDefinition, out (string Formatter, string? Bulk) entry))
            {
                return named.IsGenericType
                    ? Bind(entry, named.TypeArguments)
                    : $"{Formatters}.{entry.Formatter}";
            }

            if (!named.IsUnmanagedType || ContainsNativeStorage(named))
            {
                return null;
            }

            ITypeSymbol? element = FixedElement(named);
            if (element is not null)
            {
                return Bind(_builtIns[_nativeList!], new[] { element }, named);
            }

            raw = true;
            return $"{Formatters}.UnmanagedFormatter<{FullName(type)}>";
        }

        private string? Bind((string Formatter, string? Bulk) entry, IEnumerable<ITypeSymbol> elements, ITypeSymbol? container = null)
        {
            List<string> arguments = new();
            if (container is not null)
            {
                arguments.Add(FullName(container));
            }

            bool allRaw = true;
            List<string> children = new();
            foreach (ITypeSymbol element in elements)
            {
                string? child = GetFormatterType(element, out bool raw);
                if (child is null || HasAttribute(element, NativeContainer))
                {
                    return null;
                }

                arguments.Add(FullName(element));
                children.Add(child);
                allRaw &= raw;
            }

            if (entry.Bulk is not null && allRaw)
            {
                return $"{Formatters}.{entry.Bulk}<{string.Join(", ", arguments)}>";
            }

            return $"{Formatters}.{entry.Formatter}<{string.Join(", ", arguments.Concat(children))}>";
        }

        private ITypeSymbol? FixedElement(INamedTypeSymbol type)
        {
            if (_nativeList is null ||
                !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, _nativeList.ContainingAssembly))
            {
                return null;
            }

            return type.AllInterfaces.FirstOrDefault(i =>
                SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, _nativeList))?.TypeArguments[0];
        }

        private bool ContainsNativeStorage(ITypeSymbol type)
        {
            if (type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer
                || type.SpecialType is SpecialType.System_IntPtr or SpecialType.System_UIntPtr
                || HasAttribute(type, NativeContainer)
                || type.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, _nativeDisposable)))
            {
                return true;
            }

            if (type.SpecialType != SpecialType.None || type.TypeKind == TypeKind.Enum)
            {
                return false;
            }

            if (type is INamedTypeSymbol named && FixedElement(named) is ITypeSymbol element)
            {
                return ContainsNativeStorage(element);
            }

            return type.GetMembers().OfType<IFieldSymbol>()
                .Any(field => !field.IsStatic && !field.IsFixedSizeBuffer && ContainsNativeStorage(field.Type));
        }

        public static bool HasAttribute(ISymbol symbol, string name) =>
            symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == name);

        public static string FullName(ITypeSymbol type) =>
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }
}
