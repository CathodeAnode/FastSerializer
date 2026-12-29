using System;
using System.Collections.Generic;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct DictionaryFormatter<TKey, TValue> : IFormatter<Dictionary<TKey, TValue>?>
        where TKey : unmanaged
        where TValue : unmanaged
    {
        public void Serialize(ref Writer writer, in Dictionary<TKey, TValue>? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            Writer payload = writer.ReserveArray<KeyValuePair<TKey, TValue>>(value.Count);
            foreach (KeyValuePair<TKey, TValue> pair in value)
            {
                payload.WriteUnmanaged(pair);
            }
        }

        /// <summary>Reuses the destination and its comparer, or creates a dictionary with the default comparer.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The element count is incomplete.</exception>
        /// <exception cref="FastSerializerException">The count is below -1, the payload is incomplete or keys repeat.</exception>
        public void Deserialize(ref Reader reader, ref Dictionary<TKey, TValue>? value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count == -1)
            {
                value = null;
                return;
            }

            Reader payload = reader.ReadUnmanagedBlock<KeyValuePair<TKey, TValue>>(count);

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
                KeyValuePair<TKey, TValue> pair = payload.ReadUnmanaged<KeyValuePair<TKey, TValue>>();
                if (!value.TryAdd(pair.Key, pair.Value))
                {
                    ThrowHelper.ThrowMessage("The serialized dictionary contains duplicate keys.");
                }
            }
        }
    }
}
