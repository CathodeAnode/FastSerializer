using Microsoft.CodeAnalysis;

namespace CathodeAnode.FastSerializer.Generator
{
    internal static class Diagnostics
    {
        public static readonly DiagnosticDescriptor MustBePartial = Error(
            "FSG001", "Type must be partial",
            "Type '{0}' marked with [FastSerializable] must be declared partial");

        public static readonly DiagnosticDescriptor UnsupportedMemberType = Error(
            "FSG002", "Unsupported member",
            "Member '{0}.{1}' of type '{2}' cannot be serialized by [FastSerializable]");

        public static readonly DiagnosticDescriptor NestedTypeNotSupported = Error(
            "FSG003", "Nested type not supported",
            "Nested type '{0}' is not currently supported by [FastSerializable]");

        public static readonly DiagnosticDescriptor MissingParameterlessConstructor = Error(
            "FSG004", "Missing parameterless constructor",
            "Class '{0}' marked with [FastSerializable] must have a parameterless constructor");

        public static readonly DiagnosticDescriptor GenericTypeNotSupported = Error(
            "FSG005", "Generic type not supported",
            "Generic type '{0}' is not currently supported by [FastSerializable]");

        public static readonly DiagnosticDescriptor UnsupportedType = Error(
            "FSG006", "Unsupported type",
            "Type '{0}' must be a concrete class or a non-ref struct, excluding records");

        public static readonly DiagnosticDescriptor InvalidCustomFormatter = Error(
            "FSG007", "Invalid custom formatter",
            "Formatter '{2}' on member '{0}.{1}' must be a concrete struct implementing IFormatter<{3}>");

        private static DiagnosticDescriptor Error(string id, string title, string message)
        {
            return new DiagnosticDescriptor(id, title, message, "FastSerializer", DiagnosticSeverity.Error, true);
        }
    }
}
