using System;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct MemoryFormatter<T, TFormatter> : IFormatter<Memory<T>>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in Memory<T> value)
        {
            new ArrayFormatter<T, TFormatter>().Serialize(ref writer, value.Span);
        }

        public void Deserialize(ref FastSerializerReader reader, ref Memory<T> value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            if (value.Length != count)
            {
                value = new Memory<T>(new T[count]);
            }

            Span<T> destination = value.Span;
            TFormatter formatter = default;
            for (int i = 0; i < count; i++)
            {
                formatter.Deserialize(ref reader, ref destination[i]);
            }
        }
    }
}
