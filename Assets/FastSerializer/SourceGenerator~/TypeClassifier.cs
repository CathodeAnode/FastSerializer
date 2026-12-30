using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CathodeAnode.FastSerializer.Generator
{
    internal sealed class TypeClassifier
    {
        internal const string CustomFormatterAttributeName = "CathodeAnode.FastSerializer.FastFormatterAttribute";
        private const string Formatters = "global::CathodeAnode.FastSerializer.Formatters";
        private const string NativeContainer = "Unity.Collections.LowLevel.Unsafe.NativeContainerAttribute";
        private readonly INamedTypeSymbol? _nativeList;
        private readonly INamedTypeSymbol? _nativeDisposable;
        private readonly INamedTypeSymbol? _formatterInterface;
        private readonly Dictionary<INamedTypeSymbol, (string Formatter, string? Bulk)> _builtIns =
            new(SymbolEqualityComparer.Default);

        public TypeClassifier(Compilation compilation)
        {
            _nativeList = compilation.GetTypeByMetadataName("Unity.Collections.INativeList`1");
            _nativeDisposable = compilation.GetTypeByMetadataName("Unity.Collections.INativeDisposable");
            _formatterInterface = compilation.GetTypeByMetadataName("CathodeAnode.FastSerializer.IFormatter`1");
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

        public bool TryGetCustomFormatter(ISymbol member, ITypeSymbol memberType, out string? receiver, out string? invalidFormatterName)
        {
            receiver = null;
            invalidFormatterName = null;

            AttributeData? attribute = member.GetAttributes()
                .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == CustomFormatterAttributeName);
            if (attribute is null)
            {
                return false;
            }

            if (attribute.ConstructorArguments.Length != 1 ||
                attribute.ConstructorArguments[0].Value is not INamedTypeSymbol formatterSymbol)
            {
                invalidFormatterName = attribute.ConstructorArguments.Length == 1
                    ? attribute.ConstructorArguments[0].ToCSharpString()
                    : "null";
                return true;
            }

            if (_formatterInterface is null ||
                !formatterSymbol.IsValueType ||
                formatterSymbol.IsAbstract ||
                formatterSymbol.IsUnboundGenericType ||
                formatterSymbol.TypeArguments.Any(a => a.TypeKind == TypeKind.TypeParameter) ||
                !formatterSymbol.AllInterfaces.Any(i =>
                    SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, _formatterInterface) &&
                    SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], memberType)))
            {
                invalidFormatterName = formatterSymbol.ToDisplayString();
                return true;
            }

            receiver = $"default({FullName(formatterSymbol)})";
            return true;
        }

        public bool CanBlitStruct(INamedTypeSymbol type)
        {
            return CanBlitStruct(type, new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default));
        }

        private bool CanBlitStruct(INamedTypeSymbol type, HashSet<INamedTypeSymbol> visited)
        {
            if (!type.IsValueType || !type.IsUnmanagedType || ContainsNativeStorage(type))
            {
                return false;
            }

            if (!IsBlitAllowed(type))
            {
                return false;
            }

            if (!visited.Add(type))
            {
                return false;
            }

            int fieldCount = 0;
            foreach (IFieldSymbol field in type.GetMembers().OfType<IFieldSymbol>())
            {
                if (field.IsStatic || field.IsConst)
                {
                    continue;
                }

                if (field.IsFixedSizeBuffer)
                {
                    return false;
                }

                if (HasAttribute(field, "System.NonSerializedAttribute"))
                {
                    return false;
                }

                if (field.IsImplicitlyDeclared)
                {
                    if (field.AssociatedSymbol is not IPropertySymbol property ||
                        property.IsStatic ||
                        property.IsIndexer ||
                        property.DeclaredAccessibility != Accessibility.Public ||
                        property.GetMethod?.DeclaredAccessibility != Accessibility.Public ||
                        property.SetMethod?.DeclaredAccessibility != Accessibility.Public ||
                        property.SetMethod.IsInitOnly ||
                        HasAttribute(property, "System.NonSerializedAttribute") ||
                        HasAttribute(property, CustomFormatterAttributeName))
                    {
                        return false;
                    }
                }
                else
                {
                    if (field.DeclaredAccessibility != Accessibility.Public ||
                        field.IsReadOnly ||
                        HasAttribute(field, CustomFormatterAttributeName))
                    {
                        return false;
                    }
                }

                if (!CanBlitFieldType(field.Type, visited))
                {
                    return false;
                }

                fieldCount++;
            }

            // Avoid blitting empty structs as a 1-byte dummy value.
            return fieldCount > 0;
        }

        private bool CanBlitFieldType(ITypeSymbol fieldType, HashSet<INamedTypeSymbol> visited)
        {
            if (fieldType.SpecialType != SpecialType.None || fieldType.TypeKind == TypeKind.Enum)
            {
                return true;
            }

            if (fieldType is not INamedTypeSymbol named)
            {
                return false;
            }

            if (FixedElement(named) is not null)
            {
                return false;
            }

            if (HasAttribute(named, FastSerializableGenerator.AttributeName))
            {
                return CanBlitStruct(named, visited);
            }

            if (!visited.Add(named))
            {
                return true;
            }

            foreach (IFieldSymbol field in named.GetMembers().OfType<IFieldSymbol>())
            {
                if (field.IsStatic || field.IsConst || field.IsFixedSizeBuffer)
                {
                    continue;
                }

                if (!CanBlitFieldType(field.Type, visited))
                {
                    return false;
                }
            }

            return true;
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

        private static bool IsBlitAllowed(INamedTypeSymbol type)
        {
            AttributeData? attribute = type.GetAttributes()
                .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == FastSerializableGenerator.AttributeName);
            if (attribute is null)
            {
                return true;
            }

            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (argument.Key == "AllowBlit" && argument.Value.Value is bool allowBlit)
                {
                    return allowBlit;
                }
            }

            return true;
        }

        public static string FullName(ITypeSymbol type) =>
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }
}
