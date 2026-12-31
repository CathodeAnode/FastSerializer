using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int), typeof(UnmanagedFormatter<int>) })]
    public readonly struct NativeHashSetFormatter<T, TFormatter> : IFormatter<NativeHashSet<T>>
        where T : unmanaged, IEquatable<T>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeHashSet<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the NativeHashSet before serialization.");
            }

            writer.WriteUnmanaged(value.Count);
            foreach (T item in value)
            {
                default(TFormatter).Serialize(ref writer, item);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeHashSet<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the NativeHashSet before deserialization.");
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
                if (!value.Add(item))
                {
                    ThrowHelper.ThrowMessage("The serialized set contains duplicate elements.");
                }
            }
        }
    }
}
