using System;
using System.Collections.Generic;
#if NET8_0_OR_GREATER
using System.Runtime.InteropServices;
#else
using System.Buffers;
#endif

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct ListFormatter<TElement> : IFormatter<List<TElement>?>
        where TElement : unmanaged
    {
        /// <exception cref="ArgumentException">The element count and list data do not fit in the remaining buffer.</exception>
        public void Serialize(ref Writer writer, in List<TElement>? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

#if NET8_0_OR_GREATER
            writer.WriteLengthPrefixedSpan<TElement>(CollectionsMarshal.AsSpan(value));
#else
            int count = value.Count;
            Writer payload = writer.ReserveArray<TElement>(count);
            if (count > 0)
            {
                WriteBlocks(ref payload, value, count);
            }
#endif
        }

        /// <summary>Reuses the list and its capacity when possible. A count of -1 restores null.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The element count is incomplete.</exception>
        /// <exception cref="FastSerializerException">The count is below -1 or the payload is incomplete.</exception>
        public void Deserialize(ref Reader reader, ref List<TElement>? value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count == -1)
            {
                value = null;
                return;
            }

            Reader payload = reader.ReadUnmanagedBlock<TElement>(count);
            value ??= new List<TElement>(count);
#if NET8_0_OR_GREATER
            CollectionsMarshal.SetCount(value, count);
            payload.ReadUnmanagedSpan(CollectionsMarshal.AsSpan(value));
#else
            value.Clear();
            if (count > 0)
            {
                ReadBlocks(ref payload, value, count);
            }
#endif
        }

#if !NET8_0_OR_GREATER
        // Unity's .NET Standard profile has no public span view of List<T>.
        // Use bounded bulk copies instead of renting storage for the entire list.
        private static unsafe TElement[] RentBlock(int count)
        {
            const int BlockBytes = 16 * 1024;
            int blockLength = Math.Max(1, BlockBytes / sizeof(TElement));
            return ArrayPool<TElement>.Shared.Rent(Math.Min(count, blockLength));
        }

        private static void WriteBlocks(ref Writer writer, List<TElement> value, int count)
        {
            TElement[] block = RentBlock(count);
            try
            {
                int offset = 0;
                while (offset < count)
                {
                    int length = Math.Min(count - offset, block.Length);
                    value.CopyTo(offset, block, 0, length);
                    writer.WriteUnmanagedSpan<TElement>(block.AsSpan(0, length));
                    offset += length;
                }
            }
            finally
            {
                ArrayPool<TElement>.Shared.Return(block);
            }
        }

        private static void ReadBlocks(ref Reader reader, List<TElement> value, int count)
        {
            if (value.Capacity < count)
            {
                value.Capacity = count;
            }

            TElement[] block = RentBlock(count);
            try
            {
                while (count >= block.Length)
                {
                    reader.ReadUnmanagedSpan(block.AsSpan());
                    value.AddRange(block);
                    count -= block.Length;
                }

                // A rented array can be larger than the final block.
                reader.ReadUnmanagedSpan(block.AsSpan(0, count));
                for (int i = 0; i < count; i++)
                {
                    value.Add(block[i]);
                }
            }
            finally
            {
                ArrayPool<TElement>.Shared.Return(block);
            }
        }
#endif
    }
}
