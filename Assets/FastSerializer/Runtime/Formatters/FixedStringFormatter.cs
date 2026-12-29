using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(FixedString32Bytes) })]
    public readonly struct FixedStringFormatter<T> : IFormatter<T>
        where T : unmanaged, INativeList<byte>, IUTF8Bytes
    {
        /// <exception cref="ArgumentException">The byte count and UTF-8 data do not fit in the remaining buffer.</exception>
        public unsafe void Serialize(ref Writer writer, in T value)
        {
            fixed (T* ptr = &value)
            {
                writer.WriteLengthPrefixedSpan(new ReadOnlySpan<byte>(ptr->GetUnsafePtr(), ptr->Length));
            }
        }

        /// <exception cref="ArgumentOutOfRangeException">The length prefix is incomplete.</exception>
        /// <exception cref="FastSerializerException">The length is invalid or the payload is incomplete. The destination is unchanged.</exception>
        public unsafe void Deserialize(ref Reader reader, ref T value)
        {
            int length = reader.ReadUnmanaged<int>();
            if (length < 0 || length > value.Capacity)
            {
                ThrowHelper.ThrowInvalidLength(length, value.Capacity);
            }

            Reader payload = reader.ReadUnmanagedBlock<byte>(length);
            if (!value.TryResize(length, NativeArrayOptions.UninitializedMemory))
            {
                ThrowHelper.ThrowInvalidLength(length, value.Capacity);
            }

            fixed (T* ptr = &value)
            {
                payload.ReadUnmanagedSpan(new Span<byte>(ptr->GetUnsafePtr(), length));
            }
        }
    }
}
