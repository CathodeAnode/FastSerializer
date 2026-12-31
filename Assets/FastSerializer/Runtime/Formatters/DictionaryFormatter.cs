using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct DictionaryFormatter<TKey, TValue> : IFormatter<Dictionary<TKey, TValue>?>
        where TKey : unmanaged
        where TValue : unmanaged
    {
        /// <exception cref="FastSerializerException">The count and data do not fit in the remaining buffer.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Serialize(ref FastSerializerWriter writer, in Dictionary<TKey, TValue>? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            int count = value.Count;
            int elementSize = sizeof(KeyValuePair<TKey, TValue>);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)count * elementSize);
#if NET8_0_OR_GREATER
            ref byte cursor = ref MemoryMarshal.GetReference(bytes);
            Unsafe.WriteUnaligned(ref cursor, count);
            cursor = ref Unsafe.Add(ref cursor, sizeof(int));
            foreach (KeyValuePair<TKey, TValue> pair in value)
            {
                Unsafe.WriteUnaligned(ref cursor, pair);
                cursor = ref Unsafe.Add(ref cursor, elementSize);
            }
#else
            MemoryMarshal.Write(bytes, ref count);
            Span<byte> payload = bytes.Slice(sizeof(int));
            foreach (KeyValuePair<TKey, TValue> pair in value)
            {
                KeyValuePair<TKey, TValue> copy = pair;
                MemoryMarshal.Write(payload, ref copy);
                payload = payload.Slice(elementSize);
            }
#endif
        }

        /// <summary>Reuses the destination and its comparer, or creates a dictionary with the default comparer.</summary>
        /// <exception cref="FastSerializerException">The count is below -1, the input is incomplete or keys repeat.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Deserialize(ref FastSerializerReader reader, ref Dictionary<TKey, TValue>? value)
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
                Dictionary<TKey, TValue> target = new Dictionary<TKey, TValue>(count);
                ReadEntries(bytes, target, count);
                value = target;
                return;
            }

            value.Clear();
            value.EnsureCapacity(count);
            ReadEntries(bytes, value, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe void ReadEntries(ReadOnlySpan<byte> bytes, Dictionary<TKey, TValue> target, int count)
        {
            int elementSize = sizeof(KeyValuePair<TKey, TValue>);
#if NET8_0_OR_GREATER
            ref byte cursor = ref MemoryMarshal.GetReference(bytes);
            for (int i = 0; i < count; i++)
            {
                KeyValuePair<TKey, TValue> pair = Unsafe.ReadUnaligned<KeyValuePair<TKey, TValue>>(ref cursor);
                cursor = ref Unsafe.Add(ref cursor, elementSize);
                ref TValue slot = ref CollectionsMarshal.GetValueRefOrAddDefault(target, pair.Key, out bool exists);
                if (exists)
                {
                    ThrowHelper.ThrowMessage("The serialized dictionary contains duplicate keys.");
                }
                slot = pair.Value;
            }
#else
            for (int i = 0; i < count; i++)
            {
                KeyValuePair<TKey, TValue> pair = MemoryMarshal.Read<KeyValuePair<TKey, TValue>>(bytes);
                bytes = bytes.Slice(elementSize);
                if (!target.TryAdd(pair.Key, pair.Value))
                {
                    ThrowHelper.ThrowMessage("The serialized dictionary contains duplicate keys.");
                }
            }
#endif
        }
    }

    public readonly struct DictionaryFormatter<TKey, TValue, TKeyFormatter, TValueFormatter> : IFormatter<Dictionary<TKey, TValue>?>
        where TKey : notnull
        where TKeyFormatter : struct, IFormatter<TKey>
        where TValueFormatter : struct, IFormatter<TValue>
    {
        public void Serialize(ref FastSerializerWriter writer, in Dictionary<TKey, TValue>? value)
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

        public void Deserialize(ref FastSerializerReader reader, ref Dictionary<TKey, TValue>? value)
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

            if (value is null)
            {
                Dictionary<TKey, TValue> target = new Dictionary<TKey, TValue>(count);
                ReadEntries(ref reader, target, count);
                value = target;
                return;
            }

            value.Clear();
            value.EnsureCapacity(count);
            ReadEntries(ref reader, value, count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void ReadEntries(ref FastSerializerReader reader, Dictionary<TKey, TValue> target, int count)
        {
            TKeyFormatter keys = default;
            TValueFormatter values = default;
            for (int i = 0; i < count; i++)
            {
                TKey key = default!;
                TValue item = default!;
                keys.Deserialize(ref reader, ref key);
                values.Deserialize(ref reader, ref item);
                if (key is null || !target.TryAdd(key, item))
                {
                    ThrowHelper.ThrowMessage("The serialized dictionary contains a null or duplicate key.");
                }
            }
        }
    }
}
