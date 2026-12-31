using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct ListFormatter<TElement> : IFormatter<List<TElement>?>
        where TElement : unmanaged
    {
        private const int BulkCopyThreshold = 32;

        /// <exception cref="FastSerializerException">The element count and list data do not fit in the remaining buffer.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Serialize(ref FastSerializerWriter writer, in List<TElement>? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            int count = value.Count;
            long payloadBytes = (long)count * sizeof(TElement);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + payloadBytes);
#if NET8_0_OR_GREATER
            Unsafe.WriteUnaligned(ref MemoryMarshal.GetReference(bytes), count);
            if (count > 0)
            {
                MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(value)).CopyTo(bytes.Slice(sizeof(int)));
            }
#else
            FastSerializerWriter.WriteAt(bytes, 0, in count);
            if (count <= 0)
            {
                return;
            }

            Span<byte> payload = bytes.Slice(sizeof(int));
            if (count >= BulkCopyThreshold)
            {
                TElement[] rented = ArrayPool<TElement>.Shared.Rent(count);
                try
                {
                    value.CopyTo(0, rented, 0, count);
                    fixed (TElement* source = rented)
                    fixed (byte* destination = payload)
                    {
                        Buffer.MemoryCopy(source, destination, payloadBytes, payloadBytes);
                    }
                }
                finally
                {
                    ArrayPool<TElement>.Shared.Return(rented);
                }
                return;
            }

            for (int i = 0; i < count; i++)
            {
                TElement element = value[i];
                MemoryMarshal.Write(payload, ref element);
                payload = payload.Slice(sizeof(TElement));
            }
#endif
        }

        /// <summary>Reuses the list and its capacity when possible. A count of -1 restores null.</summary>
        /// <exception cref="FastSerializerException">The count is below -1 or the input is incomplete.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Deserialize(ref FastSerializerReader reader, ref List<TElement>? value)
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

            long payloadBytes = (long)count * sizeof(TElement);
            ReadOnlySpan<byte> bytes = reader.ReadBytes(payloadBytes);

            value ??= new List<TElement>(count);
#if NET8_0_OR_GREATER
            CollectionsMarshal.SetCount(value, count);
            if (count > 0)
            {
                bytes.CopyTo(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(value)));
            }
#else
            value.Clear();
            if (value.Capacity < count)
            {
                value.Capacity = count;
            }

            if (count <= 0)
            {
                return;
            }

            if (count >= BulkCopyThreshold)
            {
                TElement[] rented = ArrayPool<TElement>.Shared.Rent(count);
                try
                {
                    fixed (byte* source = bytes)
                    fixed (TElement* destination = rented)
                    {
                        Buffer.MemoryCopy(source, destination, payloadBytes, payloadBytes);
                    }

                    value.AddRange(new ArraySegment<TElement>(rented, 0, count));
                }
                finally
                {
                    ArrayPool<TElement>.Shared.Return(rented);
                }
                return;
            }

            for (int i = 0; i < count; i++)
            {
                value.Add(MemoryMarshal.Read<TElement>(bytes));
                bytes = bytes.Slice(sizeof(TElement));
            }
#endif
        }
    }

    public readonly struct ListFormatter<T, TFormatter> : IFormatter<List<T>?>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in List<T>? value)
        {
            writer.WriteUnmanaged(value?.Count ?? -1);
            if (value is null)
            {
                return;
            }

            TFormatter formatter = default;
            foreach (T item in value)
            {
                formatter.Serialize(ref writer, in item);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref List<T>? value)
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

            value ??= new List<T>(count);
            TFormatter formatter = default;
            int reused = Math.Min(count, value.Count);
            for (int i = 0; i < reused; i++)
            {
                T item = value[i];
                formatter.Deserialize(ref reader, ref item);
                value[i] = item;
            }

            if (value.Count > count)
            {
                value.RemoveRange(count, value.Count - count);
            }

            if (value.Capacity < count)
            {
                value.Capacity = count;
            }

            for (int i = reused; i < count; i++)
            {
                T item = default!;
                formatter.Deserialize(ref reader, ref item);
                value.Add(item);
            }
        }
    }
}
