using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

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
            if (value.Capacity < count)
            {
                value.Capacity = count;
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
        public void Serialize(ref Writer writer, in List<T>? value)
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

        public void Deserialize(ref Reader reader, ref List<T>? value)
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

            value ??= new List<T>();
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

            for (int i = reused; i < count; i++)
            {
                T item = default!;
                formatter.Deserialize(ref reader, ref item);
                value.Add(item);
            }
        }
    }
}
