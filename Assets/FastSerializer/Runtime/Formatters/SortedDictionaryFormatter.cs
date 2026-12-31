using System;
using System.Collections.Generic;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct SortedDictionaryFormatter<TKey, TValue, TKeyFormatter, TValueFormatter> : IFormatter<SortedDictionary<TKey, TValue>?>
        where TKey : notnull
        where TKeyFormatter : struct, IFormatter<TKey>
        where TValueFormatter : struct, IFormatter<TValue>
    {
        public void Serialize(ref FastSerializerWriter writer, in SortedDictionary<TKey, TValue>? value)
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

        public void Deserialize(ref FastSerializerReader reader, ref SortedDictionary<TKey, TValue>? value)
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

            value ??= new SortedDictionary<TKey, TValue>();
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
