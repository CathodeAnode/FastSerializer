using System.Linq;
using Microsoft.CodeAnalysis;

namespace CathodeAnode.FastSerializer.Generator
{
    internal static class TypeClassifier
    {
        private const string Formatters = "global::CathodeAnode.FastSerializer.Formatters";

        // Return the concrete receiver for both Serialize and Deserialize. Generated calls
        // never need a registry lookup, interface dispatch or boxing.
        public static string? GetReceiver(ITypeSymbol type)
        {
            if (type.SpecialType == SpecialType.System_String)
            {
                return $"default({Formatters}.StringFormatter)";
            }

            if (type is IArrayTypeSymbol array && array.IsSZArray && CanCopyRaw(array.ElementType))
            {
                return Formatter("ArrayFormatter", array.ElementType);
            }

            if (type is not INamedTypeSymbol named || named.IsRefLikeType)
            {
                return null;
            }

            if (HasAttribute(named, FastSerializableGenerator.AttributeName))
            {
                return FullName(named);
            }

            if (named.IsGenericType)
            {
                string? formatter = GetGenericFormatter(named);
                if (formatter is not null)
                {
                    return named.TypeArguments.All(CanCopyRaw)
                        ? Formatter(formatter, named.TypeArguments.ToArray())
                        : null;
                }
            }

            if (!named.IsUnmanagedType)
            {
                return null;
            }

            bool fixedString = named.AllInterfaces.Any(i => i.ToDisplayString() == "Unity.Collections.INativeList<byte>")
                && named.AllInterfaces.Any(i => i.ToDisplayString() == "Unity.Collections.IUTF8Bytes");
            return Formatter(fixedString ? "FixedStringFormatter" : "UnmanagedFormatter", named);
        }

        private static string? GetGenericFormatter(INamedTypeSymbol type)
        {
            if (type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            {
                return "NullableFormatter";
            }

            return (type.ContainingNamespace.ToDisplayString(), type.MetadataName) switch
            {
                ("System.Collections.Generic", "List`1") => "ListFormatter",
                ("System.Collections.Generic", "Dictionary`2") => "DictionaryFormatter",
                ("Unity.Collections", "NativeList`1") => "NativeListFormatter",
                _ => null
            };
        }

        private static bool CanCopyRaw(ITypeSymbol type)
        {
            // A bulk copy must not bypass generated member selection or copy a native list handle.
            return type is INamedTypeSymbol named && named.IsUnmanagedType && !named.IsRefLikeType
                && !HasAttribute(named, FastSerializableGenerator.AttributeName)
                && GetGenericFormatter(named) is null;
        }

        public static bool HasAttribute(ISymbol symbol, string name)
        {
            return symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == name);
        }

        public static string FullName(ITypeSymbol type)
        {
            return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }

        private static string Formatter(string name, params ITypeSymbol[] arguments)
        {
            string types = string.Join(", ", arguments.Select(FullName));
            return $"default({Formatters}.{name}<{types}>)";
        }
    }
}
