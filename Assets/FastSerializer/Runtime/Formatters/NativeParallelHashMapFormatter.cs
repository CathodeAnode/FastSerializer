using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int), typeof(int), typeof(UnmanagedFormatter<int>), typeof(UnmanagedFormatter<int>) })]
    public readonly struct NativeParallelHashMapFormatter<TKey, TValue, TKeyFormatter, TValueFormatter> : IFormatter<NativeParallelHashMap<TKey, TValue>>
        where TKey : unmanaged, IEquatable<TKey>
        where TValue : unmanaged
        where TKeyFormatter : struct, IFormatter<TKey>
        where TValueFormatter : struct, IFormatter<TValue>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeParallelHashMap<TKey, TValue> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the NativeParallelHashMap before serialization.");
            }

            writer.WriteUnmanaged(value.Count());
            foreach (KeyValue<TKey, TValue> pair in value)
            {
                default(TKeyFormatter).Serialize(ref writer, pair.Key);
                default(TValueFormatter).Serialize(ref writer, in pair.Value);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeParallelHashMap<TKey, TValue> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the NativeParallelHashMap before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            value.Clear();
            for (int i = 0; i < count; i++)
            {
                TKey key = default;
                TValue item = default;
                default(TKeyFormatter).Deserialize(ref reader, ref key);
                default(TValueFormatter).Deserialize(ref reader, ref item);
                if (!value.TryAdd(key, item))
                {
                    ThrowHelper.ThrowMessage("The serialized map contains duplicate keys.");
                }
            }
        }
    }
}
