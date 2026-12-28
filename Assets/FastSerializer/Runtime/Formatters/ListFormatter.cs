using System;
using System.Collections.Generic;
#if NET10_0_OR_GREATER
using System.Runtime.InteropServices;
#else
using System.Buffers;
#endif

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct ListFormatter<TElement> : IFormatter<List<TElement>>
        where TElement : unmanaged
    {
#if !NET10_0_OR_GREATER
        // Bound temporary storage on targets without a public span view of List<T>.
        private static unsafe TElement[] RentBuffer(int count)
        {
            const int BlockBytes = 16 * 1024;
            int elements = Math.Max(1, BlockBytes / sizeof(TElement));
            return ArrayPool<TElement>.Shared.Rent(Math.Min(count, elements));
        }
#endif

        /// <exception cref="ArgumentException">The element count and list data do not fit in the remaining buffer.</exception>
        public void Serialize(ref Writer writer, in List<TElement> value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            int count = value.Count;
            CollectionHelper<TElement>.WriteCount(ref writer, count);
#if NET10_0_OR_GREATER // For Unity 7
            writer.WriteUnmanagedSpan<TElement>(CollectionsMarshal.AsSpan(value));
#else
            if (count == 0)
            {
                return;
            }

            TElement[] buffer = RentBuffer(count);
            try
            {
                int offset = 0;
                while (offset < count)
                {
                    int length = Math.Min(count - offset, buffer.Length);
                    value.CopyTo(offset, buffer, 0, length);
                    writer.WriteUnmanagedSpan<TElement>(buffer.AsSpan(0, length));
                    offset += length;
                }
            }
            finally
            {
                ArrayPool<TElement>.Shared.Return(buffer);
            }
#endif
        }

        /// <summary>Reuses the existing list and its capacity, or creates a list sized to the serialized count. A serialized count of -1 sets <paramref name="value"/> to <see langword="null"/>.</summary>
        /// <exception cref="FastSerializerException">The element count is less than -1 or the input is incomplete.</exception>
        public unsafe void Deserialize(ref Reader reader, ref List<TElement> value)
        {
            if (reader.Remaining < sizeof(int))
            {
                ThrowHelper.ThrowInsufficientBuffer(sizeof(int), reader.Remaining);
            }

            int count = reader.ReadUnmanaged<int>();
            if (count == -1)
            {
                value = null;
                return;
            }

            if (count < 0)
            {
                ThrowHelper.ThrowInvalidLength(count, int.MaxValue);
            }

            long bytes = (long)count * sizeof(TElement);
            if (bytes > reader.Remaining)
            {
                ThrowHelper.ThrowInsufficientBuffer(bytes, reader.Remaining);
            }

            value ??= new List<TElement>(count);
#if NET10_0_OR_GREATER // For Unity 7
            CollectionsMarshal.SetCount(value, count);
            reader.ReadUnmanagedSpan(CollectionsMarshal.AsSpan(value));
#else
            value.Clear();
            if (value.Capacity < count)
            {
                value.Capacity = count;
            }

            if (count == 0)
            {
                return;
            }

            TElement[] buffer = RentBuffer(count);
            try
            {
                while (count >= buffer.Length)
                {
                    reader.ReadUnmanagedSpan(buffer.AsSpan());
                    value.AddRange(buffer);
                    count -= buffer.Length;
                }

                // Add only the populated part of the final block without boxing an ArraySegment.
                if (count > 0)
                {
                    reader.ReadUnmanagedSpan(buffer.AsSpan(0, count));
                    for (int i = 0; i < count; i++)
                    {
                        value.Add(buffer[i]);
                    }
                }
            }
            finally
            {
                ArrayPool<TElement>.Shared.Return(buffer);
            }
#endif
        }
    }
}
