using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Serializes unmanaged values using their native layout and byte order.</summary>
    [GenerateTestsForBurstCompatibility]
    public static class Serializer
    {
        /// <summary>Returns a new array containing one value, including any padding.</summary>
        [ExcludeFromBurstCompatTesting("Returns managed byte array")]
        public static unsafe byte[] Serialize<T>(in T value)
            where T : unmanaged
        {
            byte[] bytes = new byte[sizeof(T)];
            Serialize(bytes, in value);
            return bytes;
        }

        /// <summary>Writes one value to the destination and returns the byte count.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public static int Serialize<T>(Span<byte> destination, in T value)
            where T : unmanaged
        {
            Writer writer = new(destination);
            writer.WriteUnmanaged(in value);
            return writer.WrittenCount;
        }

        /// <summary>Reads the first value from the source, ignoring trailing bytes.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public static T Deserialize<T>(ReadOnlySpan<byte> source)
            where T : unmanaged
        {
            Reader reader = new(source);
            return reader.ReadUnmanaged<T>();
        }

        /// <summary>Overwrites the destination and returns the number of bytes consumed.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public static int Deserialize<T>(ReadOnlySpan<byte> source, ref T value)
            where T : unmanaged
        {
            Reader reader = new(source);
            value = reader.ReadUnmanaged<T>();
            return reader.Consumed;
        }
    }
}
