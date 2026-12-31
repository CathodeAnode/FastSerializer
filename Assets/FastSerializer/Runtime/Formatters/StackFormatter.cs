using System;
using System.Collections.Generic;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct StackFormatter<T, TFormatter> : IFormatter<Stack<T>?>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in Stack<T>? value)
        {
            writer.WriteUnmanaged(value?.Count ?? -1);
            if (value is null)
            {
                return;
            }

            // Stack.ToArray returns the top element first. Write bottom first for Push.
            TFormatter formatter = default;
            T[] items = value.ToArray();
            for (int i = items.Length - 1; i >= 0; i--)
            {
                formatter.Serialize(ref writer, in items[i]);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref Stack<T>? value)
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

            value ??= new Stack<T>();
            value.Clear();
            TFormatter formatter = default;
            for (int i = 0; i < count; i++)
            {
                T item = default!;
                formatter.Deserialize(ref reader, ref item);
                value.Push(item);
            }
        }
    }
}
