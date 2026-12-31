using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct CollectionFormatter<TCollection, TElement> : IFormatter<TCollection>
        where TCollection : ICollection<TElement>, new()
        where TElement : unmanaged
    {
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        /// <exception cref="FastSerializerException">The count and data do not fit in the remaining buffer.</exception>
        public unsafe void Serialize(ref FastSerializerWriter writer, in TCollection value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            int count = value.Count;
            if (count < 0)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(value));
            }

            int elementSize = sizeof(TElement);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)count * elementSize);
#if NET8_0_OR_GREATER
            ref byte cursor = ref MemoryMarshal.GetReference(bytes);
            Unsafe.WriteUnaligned(ref cursor, count);
            cursor = ref Unsafe.Add(ref cursor, sizeof(int));
            foreach (TElement element in value)
            {
                Unsafe.WriteUnaligned(ref cursor, element);
                cursor = ref Unsafe.Add(ref cursor, elementSize);
            }
#else
            MemoryMarshal.Write(bytes, ref count);
            Span<byte> payload = bytes.Slice(sizeof(int));
            foreach (TElement element in value)
            {
                TElement copy = element;
                MemoryMarshal.Write(payload, ref copy);
                payload = payload.Slice(elementSize);
            }
#endif
        }

        /// <summary>Clears and refills the existing collection, or creates one if <paramref name="value"/> is <see langword="null"/>.</summary>
        /// <remarks>
        /// A count of zero still clears the collection. Other references to the same collection see the changes.
        /// </remarks>
        /// <exception cref="FastSerializerException">The element count is negative or the input is incomplete.</exception>
        /// <exception cref="NotSupportedException">The collection does not support clearing or adding elements.</exception>
        public unsafe void Deserialize(ref FastSerializerReader reader, [AllowNull] ref TCollection value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            int elementSize = sizeof(TElement);
            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * elementSize);

            if (value is null)
            {
                value = new TCollection();
            }
            else
            {
                value.Clear();
            }

#if NET8_0_OR_GREATER
            ref byte cursor = ref MemoryMarshal.GetReference(bytes);
            for (int i = 0; i < count; i++)
            {
                value.Add(Unsafe.ReadUnaligned<TElement>(ref cursor));
                cursor = ref Unsafe.Add(ref cursor, elementSize);
            }
#else
            for (int i = 0; i < count; i++)
            {
                value.Add(MemoryMarshal.Read<TElement>(bytes));
                bytes = bytes.Slice(elementSize);
            }
#endif
        }
    }
}
