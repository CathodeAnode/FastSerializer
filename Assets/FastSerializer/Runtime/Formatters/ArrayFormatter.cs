using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct ArrayFormatter<TElement> : IFormatter<TElement[]>
        where TElement : unmanaged
    {
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        /// <exception cref="FastSerializerException">The element count and array data do not fit in the remaining buffer.</exception>
        [ExcludeFromBurstCompatTesting("Managed array")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Serialize(ref FastSerializerWriter writer, in TElement[] value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            Serialize(ref writer, value.AsSpan());
        }

        /// <exception cref="FastSerializerException">The element count and span data do not fit in the remaining buffer.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Serialize(ref FastSerializerWriter writer, ReadOnlySpan<TElement> value)
        {
            int count = value.Length;
            long payloadBytes = (long)count * sizeof(TElement);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + payloadBytes);
#if NET8_0_OR_GREATER
            ref byte destination = ref MemoryMarshal.GetReference(bytes);
            Unsafe.WriteUnaligned(ref destination, count);
            if (count > 0)
            {
                fixed (TElement* source = value)
                {
                    Unsafe.CopyBlockUnaligned(ref Unsafe.Add(ref destination, sizeof(int)), ref *(byte*)source, (uint)payloadBytes);
                }
            }
#else
            fixed (byte* destination = bytes)
            {
                Buffer.MemoryCopy(&count, destination, sizeof(int), sizeof(int));
                if (count > 0)
                {
                    fixed (TElement* source = value)
                    {
                        Buffer.MemoryCopy(source, destination + sizeof(int), payloadBytes, payloadBytes);
                    }
                }
            }
#endif
        }

        /// <summary>Reuses the destination array only when its length exactly matches the serialized element count.</summary>
        /// <remarks>
        /// If <paramref name="value"/> is <see langword="null"/>, too short, or too long, the method assigns
        /// a new array of the exact length, using <see cref="Array.Empty{TElement}"/> for a count of zero.
        /// Other references to the original array see the new elements only when the array is reused.
        /// </remarks>
        /// <exception cref="FastSerializerException">The element count is negative or the input is incomplete.</exception>
        [ExcludeFromBurstCompatTesting("Managed array")]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Deserialize(ref FastSerializerReader reader, [AllowNull] ref TElement[] value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            long payloadBytes = (long)count * sizeof(TElement);
            ReadOnlySpan<byte> bytes = reader.ReadBytes(payloadBytes);

            if (value is null || value.Length != count)
            {
                value = count == 0 ? Array.Empty<TElement>() : new TElement[count];
            }

            if (count > 0)
            {
                fixed (byte* source = bytes)
                fixed (TElement* destination = value)
                {
                    Buffer.MemoryCopy(source, destination, payloadBytes, payloadBytes);
                }
            }
        }
    }

    public readonly struct ArrayFormatter<T, TFormatter> : IFormatter<T[]>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in T[] value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            Serialize(ref writer, value.AsSpan());
        }

        public void Serialize(ref FastSerializerWriter writer, ReadOnlySpan<T> value)
        {
            TFormatter formatter = default;
            writer.WriteUnmanaged(value.Length);
            foreach (ref readonly T item in value)
            {
                formatter.Serialize(ref writer, in item);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, [AllowNull] ref T[] value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            if (value is null || value.Length != count)
            {
                value = count == 0 ? Array.Empty<T>() : new T[count];
            }

            TFormatter formatter = default;
            for (int i = 0; i < count; i++)
            {
                formatter.Deserialize(ref reader, ref value[i]);
            }
        }
    }
}
