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
                int length = ptr->Length;
                CollectionHelper<byte>.WriteCount(ref writer, length);
                writer.WriteBytes(new ReadOnlySpan<byte>(ptr->GetUnsafePtr(), length));
            }
        }

        /// <exception cref="FastSerializerException">The length is invalid or the input is incomplete. The destination is unchanged.</exception>
        public unsafe void Deserialize(ref Reader reader, ref T value)
        {
            int length = CollectionHelper<byte>.ReadCount(ref reader, value.Capacity);
            if (!value.TryResize(length, NativeArrayOptions.UninitializedMemory))
            {
                ThrowHelper.ThrowInvalidLength(length, value.Capacity);
            }

            fixed (T* ptr = &value)
            {
                reader.ReadBytes(length).CopyTo(new Span<byte>(ptr->GetUnsafePtr(), length));
            }
        }
    }
}
