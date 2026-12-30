using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct DictionaryFormatter<TKey, TValue> : IFormatter<Dictionary<TKey, TValue>?>
        where TKey : unmanaged
        where TValue : unmanaged
    {
        /// <exception cref="FastSerializerException">The count and data do not fit in the remaining buffer.</exception>
        public unsafe void Serialize(ref Writer writer, in Dictionary<TKey, TValue>? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            int count = value.Count;
            int elementSize = sizeof(KeyValuePair<TKey, TValue>);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)count * elementSize);
            BitConverter.TryWriteBytes(bytes, count);
            Span<byte> payload = bytes.Slice(sizeof(int));
            foreach (KeyValuePair<TKey, TValue> pair in value)
            {
                new ReadOnlySpan<byte>(&pair, elementSize).CopyTo(payload);
                payload = payload.Slice(elementSize);
            }
        }

        /// <summary>Reuses the destination and its comparer, or creates a dictionary with the default comparer.</summary>
        /// <exception cref="FastSerializerException">The count is below -1, the input is incomplete or keys repeat.</exception>
        public unsafe void Deserialize(ref Reader reader, ref Dictionary<TKey, TValue>? value)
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

            int elementSize = sizeof(KeyValuePair<TKey, TValue>);
            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * elementSize);

            if (value is null)
            {
                value = new Dictionary<TKey, TValue>(count);
            }
            else
            {
                value.Clear();
                value.EnsureCapacity(count);
            }

            for (int i = 0; i < count; i++)
            {
                KeyValuePair<TKey, TValue> pair = MemoryMarshal.Read<KeyValuePair<TKey, TValue>>(bytes);
                bytes = bytes.Slice(elementSize);
                if (!value.TryAdd(pair.Key, pair.Value))
                {
                    ThrowHelper.ThrowMessage("The serialized dictionary contains duplicate keys.");
                }
            }
        }
    }

    public readonly struct DictionaryFormatter<TKey, TValue, TKeyFormatter, TValueFormatter> : IFormatter<Dictionary<TKey, TValue>?>
        where TKey : notnull
        where TKeyFormatter : struct, IFormatter<TKey>
        where TValueFormatter : struct, IFormatter<TValue>
    {
        public void Serialize(ref Writer writer, in Dictionary<TKey, TValue>? value)
        {
            writer.WriteUnmanaged(value?.Count ?? -1);
            if (value is null)
            {
                return;
            }

            TKeyFormatter keys = default;
            TValueFormatter values = default;
            foreach (KeyValuePair<TKey, TValue> pair in value)
            {
                keys.Serialize(ref writer, pair.Key);
                values.Serialize(ref writer, pair.Value);
            }
        }

        public void Deserialize(ref Reader reader, ref Dictionary<TKey, TValue>? value)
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

            value ??= new Dictionary<TKey, TValue>();
            value.Clear();
            TKeyFormatter keys = default;
            TValueFormatter values = default;
            for (int i = 0; i < count; i++)
            {
                TKey key = default!;
                TValue item = default!;
                keys.Deserialize(ref reader, ref key);
                values.Deserialize(ref reader, ref item);
                if (key is null || !value.TryAdd(key, item))
                {
                    ThrowHelper.ThrowMessage("The serialized dictionary contains a null or duplicate key.");
                }
            }
        }
    }
}
