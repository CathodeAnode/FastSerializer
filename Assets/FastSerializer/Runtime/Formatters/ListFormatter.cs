using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
#if !NET8_0_OR_GREATER
using System.Buffers;
#endif

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct ListFormatter<TElement> : IFormatter<List<TElement>?>
        where TElement : unmanaged
    {
        /// <exception cref="FastSerializerException">The element count and list data do not fit in the remaining buffer.</exception>
        public unsafe void Serialize(ref Writer writer, in List<TElement>? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            int count = value.Count;
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)count * sizeof(TElement));
            BitConverter.TryWriteBytes(bytes, count);
            Span<byte> payload = bytes.Slice(sizeof(int));
#if NET8_0_OR_GREATER
            MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(value)).CopyTo(payload);
#else
            if (count > 0)
            {
                WriteBlocks(payload, value, count);
            }
#endif
        }

        /// <summary>Reuses the list and its capacity when possible. A count of -1 restores null.</summary>
        /// <exception cref="FastSerializerException">The count is below -1 or the input is incomplete.</exception>
        public unsafe void Deserialize(ref Reader reader, ref List<TElement>? value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count == -1)
            {
                value = null;
                return;
            }

            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * sizeof(TElement));

            value ??= new List<TElement>(count);
#if NET8_0_OR_GREATER
            CollectionsMarshal.SetCount(value, count);
            bytes.CopyTo(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(value)));
#else
            value.Clear();
            if (count > 0)
            {
                ReadBlocks(bytes, value, count);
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

        private static void WriteBlocks(Span<byte> destination, List<TElement> value, int count)
        {
            TElement[] block = RentBlock(count);
            try
            {
                int offset = 0;
                while (offset < count)
                {
                    int length = Math.Min(count - offset, block.Length);
                    value.CopyTo(offset, block, 0, length);
                    Span<byte> bytes = MemoryMarshal.AsBytes(block.AsSpan(0, length));
                    bytes.CopyTo(destination);
                    destination = destination.Slice(bytes.Length);
                    offset += length;
                }
            }
            finally
            {
                ArrayPool<TElement>.Shared.Return(block);
            }
        }

        private static void ReadBlocks(ReadOnlySpan<byte> source, List<TElement> value, int count)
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
                    Span<byte> bytes = MemoryMarshal.AsBytes(block.AsSpan());
                    source.Slice(0, bytes.Length).CopyTo(bytes);
                    source = source.Slice(bytes.Length);
                    value.AddRange(block);
                    count -= block.Length;
                }

                // A rented array can be larger than the final block.
                source.CopyTo(MemoryMarshal.AsBytes(block.AsSpan(0, count)));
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
