using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    internal static class ThrowHelper
    {
        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgumentNull(string paramName) =>
            throw new ArgumentNullException(paramName);

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgumentOutOfRange(string paramName) =>
            throw new ArgumentOutOfRangeException(paramName);

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgument(string paramName) =>
            throw new ArgumentException(paramName);

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowArgument(string message, string paramName) =>
            throw new ArgumentException(message, paramName);

        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowFormatterNotRegistered(Type type) =>
            throw new FormatterNotRegisteredException($"No formatter is registered for '{type.FullName ?? type.Name}'.");

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowMessage(string message) =>
            throw new FastSerializerException(message);

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInvalidLength(int length, int capacity) =>
            throw new FastSerializerException($"Invalid serialized length {length}. The maximum is {capacity}.");

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInsufficientBuffer(long required, int remaining) =>
            throw new FastSerializerException($"Expected {required} bytes but only {remaining} remain.");
    }
}
