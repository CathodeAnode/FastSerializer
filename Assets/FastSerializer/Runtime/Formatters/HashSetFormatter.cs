using System;
using System.Collections.Generic;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct HashSetFormatter<T, TFormatter> : IFormatter<HashSet<T>?>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in HashSet<T>? value)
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

        public void Deserialize(ref FastSerializerReader reader, ref HashSet<T>? value)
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
                value = new HashSet<T>(count);
            }
            else
            {
                value.Clear();
                value.EnsureCapacity(count);
            }

            TFormatter formatter = default;
            for (int i = 0; i < count; i++)
            {
                T item = default!;
                formatter.Deserialize(ref reader, ref item);
                if (!value.Add(item))
                {
                    ThrowHelper.ThrowMessage("The serialized set contains duplicate elements.");
                }
            }
        }
    }
}
