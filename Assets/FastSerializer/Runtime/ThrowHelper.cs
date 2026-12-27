using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace CathodeAnode.FastSerializer
{
    internal static class ThrowHelper
    {
        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowUnexpectedEndOfBuffer() =>
            throw new FastSerializerException("Unexpected end of buffer while reading.");

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInvalidMemberCount(Type type, byte expected, byte actual) =>
            throw new FastSerializerException($"Member count mismatch for '{type.FullName ?? type.Name}'. Expected at most {expected}, got {actual}.");

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInvalidLength(int length) =>
            throw new FastSerializerException($"Invalid collection or string length: {length}.");

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInvalidUnionTag(Type baseType, ushort tag) =>
            throw new FastSerializerException($"Unknown union tag {tag} for type '{baseType.FullName ?? baseType.Name}'.");

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowMaxDepthExceeded(int maxDepth) =>
            throw new FastSerializerException($"Maximum serialization depth of {maxDepth} exceeded.");

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowFormatterNotRegistered(Type type) =>
            throw new FormatterNotRegisteredException($"No formatter is registered for type '{type.FullName ?? type.Name}'.");

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowSerializationFailed(Type type, Exception innerException) =>
            throw new FastSerializerException($"Failed to serialize '{type.FullName ?? type.Name}'.", innerException);

        [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowDeserializationFailed(Type type, Exception innerException) =>
            throw new FastSerializerException($"Failed to deserialize '{type.FullName ?? type.Name}'.", innerException);
    }
}
