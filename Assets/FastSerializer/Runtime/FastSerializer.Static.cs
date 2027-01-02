using System;
using System.Runtime.CompilerServices;

namespace CathodeAnode.FastSerializer
{
    public sealed partial class FastSerializer
    {
        /// <summary>Serializes one value and returns an independently owned byte array.</summary>
        public static byte[] SerializeToArray<T>(in T value)
        {
            using FastSerializer serializer = new();
            serializer.Serialize(in value);
            return serializer.WrittenSpan.ToArray();
        }

        /// <summary>Reads one value directly from the supplied bytes.</summary>
        public static T? Deserialize<T>(ReadOnlySpan<byte> source)
        {
            T? value = default;
            Deserialize(source, ref value);
            return value;
        }

        /// <summary>Reads one value from the supplied bytes, reusing the destination when possible.</summary>
        public static void Deserialize<T>(ReadOnlySpan<byte> source, ref T? value)
        {
            FastSerializerReader reader = new(source);
            Deserialize(ref reader, ref value);
        }

        /// <summary>Writes one value and advances the caller's writer.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Serialize<T>(ref FastSerializerWriter writer, in T value)
        {
            FormatterProvider.Get<T>().Serialize(ref writer, in value);
        }

        /// <summary>Reads one value and advances the caller's reader, reusing the destination when possible.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Deserialize<T>(ref FastSerializerReader reader, ref T? value)
        {
            FormatterProvider.Get<T?>().Deserialize(ref reader, ref value);
        }
    }
}
