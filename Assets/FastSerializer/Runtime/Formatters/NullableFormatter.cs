using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct NullableFormatter<T> : IFormatter<Nullable<T>>
        where T : unmanaged
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Serialize(ref FastSerializerWriter writer, in Nullable<T> value)
        {
            if (!value.HasValue)
            {
                writer.WriteUnmanaged(false);
                return;
            }

            Span<byte> bytes = writer.ReserveBytes(1 + sizeof(T));
            T item = value.GetValueOrDefault();
#if NET8_0_OR_GREATER
            ref byte destination = ref MemoryMarshal.GetReference(bytes);
            destination = 1;
            Unsafe.WriteUnaligned(ref Unsafe.Add(ref destination, 1), item);
#else
            fixed (byte* destination = bytes)
            {
                *destination = 1;
                Buffer.MemoryCopy(&item, destination + 1, sizeof(T), sizeof(T));
            }
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deserialize(ref FastSerializerReader reader, ref Nullable<T> value)
        {
            if (!reader.ReadUnmanaged<bool>())
            {
                value = null;
                return;
            }

            value = reader.ReadUnmanaged<T>();
        }
    }

    public readonly struct NullableFormatter<T, TFormatter> : IFormatter<T?>
        where T : struct
        where TFormatter : struct, IFormatter<T>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Serialize(ref FastSerializerWriter writer, in T? value)
        {
            writer.WriteUnmanaged(value.HasValue);
            if (value.HasValue)
            {
                default(TFormatter).Serialize(ref writer, value.GetValueOrDefault());
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deserialize(ref FastSerializerReader reader, ref T? value)
        {
            if (!reader.ReadUnmanaged<bool>())
            {
                value = null;
                return;
            }

            T item = value.GetValueOrDefault();
            default(TFormatter).Deserialize(ref reader, ref item);
            value = item;
        }
    }
}
