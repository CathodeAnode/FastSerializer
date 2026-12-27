using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    internal static class ThrowHelper
    {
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
        public static void ThrowInvalidLength() =>
            throw new FastSerializerException("Serialized length is outside the destination's capacity.");

        [GenerateTestsForBurstCompatibility]
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowInsufficientBuffer() =>
            throw new FastSerializerException("The input buffer ended before the value was complete.");
    }
}
