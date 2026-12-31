using System;
using System.Collections.Generic;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct LinkedListFormatter<T, TFormatter> : IFormatter<LinkedList<T>?>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in LinkedList<T>? value)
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

        public void Deserialize(ref FastSerializerReader reader, ref LinkedList<T>? value)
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

            value ??= new LinkedList<T>();
            value.Clear();
            TFormatter formatter = default;
            for (int i = 0; i < count; i++)
            {
                T item = default!;
                formatter.Deserialize(ref reader, ref item);
                value.AddLast(item);
            }
        }
    }
}
