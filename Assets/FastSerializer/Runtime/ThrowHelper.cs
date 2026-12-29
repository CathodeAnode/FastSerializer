using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace CathodeAnode.FastSerializer
{
    internal static class ThrowHelper
    {
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgumentNull(string paramName) =>
            throw new ArgumentNullException(paramName);

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgumentOutOfRange(string paramName) =>
            throw new ArgumentOutOfRangeException(paramName);

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgument(string message, string paramName) =>
            throw new ArgumentException(message, paramName);

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowFormatterNotRegistered(Type type) =>
            throw new FormatterNotRegisteredException($"No formatter is registered for '{type.FullName ?? type.Name}'.");

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowMessage(string message) =>
            throw new FastSerializerException(message);

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowNegativeLength(int length) =>
            throw new FastSerializerException($"Invalid serialized length {length}. The length cannot be negative.");

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInvalidLength(int length, int capacity) =>
            throw new FastSerializerException($"Invalid serialized length {length}. The maximum is {capacity}.");

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInsufficientBuffer(long required, int remaining) =>
            throw new FastSerializerException($"Expected {required} bytes but only {remaining} remain.");
    }
}
