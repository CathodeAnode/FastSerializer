using System;
using System.Diagnostics.CodeAnalysis;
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
        public void Serialize(ref Writer writer, in TElement[] value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            Serialize(ref writer, value.AsSpan());
        }

        /// <exception cref="FastSerializerException">The element count and span data do not fit in the remaining buffer.</exception>
        public unsafe void Serialize(ref Writer writer, ReadOnlySpan<TElement> value)
        {
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)value.Length * sizeof(TElement));
            BitConverter.TryWriteBytes(bytes, value.Length);
            Span<byte> payload = bytes.Slice(sizeof(int));
            // Unity Burst cannot compile MemoryMarshal.AsBytes on this span.
            fixed (TElement* source = value)
            {
                new ReadOnlySpan<byte>(source, payload.Length).CopyTo(payload);
            }
        }

        /// <summary>Reuses the destination array only when its length exactly matches the serialized element count.</summary>
        /// <remarks>
        /// If <paramref name="value"/> is <see langword="null"/>, too short, or too long, the method assigns
        /// a new array of the exact length, using <see cref="Array.Empty{TElement}"/> for a count of zero.
        /// Other references to the original array see the new elements only when the array is reused.
        /// </remarks>
        /// <exception cref="FastSerializerException">The element count is negative or the input is incomplete.</exception>
        [ExcludeFromBurstCompatTesting("Managed array")]
        public unsafe void Deserialize(ref Reader reader, [AllowNull] ref TElement[] value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * sizeof(TElement));

            if (value is null || value.Length != count)
            {
                value = count == 0 ? Array.Empty<TElement>() : new TElement[count];
            }

            bytes.CopyTo(MemoryMarshal.AsBytes(value.AsSpan()));
        }
    }

    public readonly struct ArrayFormatter<T, TFormatter> : IFormatter<T[]>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref Writer writer, in T[] value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            Serialize(ref writer, value.AsSpan());
        }

        public void Serialize(ref Writer writer, ReadOnlySpan<T> value)
        {
            TFormatter formatter = default;
            writer.WriteUnmanaged(value.Length);
            foreach (ref readonly T item in value)
            {
                formatter.Serialize(ref writer, in item);
            }
        }

        public void Deserialize(ref Reader reader, [AllowNull] ref T[] value)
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
