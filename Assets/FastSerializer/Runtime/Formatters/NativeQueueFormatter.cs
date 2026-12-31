using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int), typeof(UnmanagedFormatter<int>) })]
    public readonly struct NativeQueueFormatter<T, TFormatter> : IFormatter<NativeQueue<T>>
        where T : unmanaged
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeQueue<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the NativeQueue before serialization.");
            }

            writer.WriteUnmanaged(value.Count);
            foreach (T item in value.AsReadOnly())
            {
                default(TFormatter).Serialize(ref writer, item);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeQueue<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the NativeQueue before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            value.Clear();
            for (int i = 0; i < count; i++)
            {
                T item = default;
                default(TFormatter).Deserialize(ref reader, ref item);
                value.Enqueue(item);
            }
        }
    }
}
