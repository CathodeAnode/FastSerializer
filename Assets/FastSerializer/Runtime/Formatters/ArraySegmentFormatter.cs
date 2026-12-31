using System;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct ArraySegmentFormatter<T, TFormatter> : IFormatter<ArraySegment<T>>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in ArraySegment<T> value)
        {
            new ArrayFormatter<T, TFormatter>().Serialize(ref writer, value.AsSpan());
        }

        public void Deserialize(ref FastSerializerReader reader, ref ArraySegment<T> value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            if (value.Count != count)
            {
                value = new ArraySegment<T>(new T[count]);
            }

            Span<T> destination = value.AsSpan();
            TFormatter formatter = default;
            for (int i = 0; i < count; i++)
            {
                formatter.Deserialize(ref reader, ref destination[i]);
            }
        }
    }
}
