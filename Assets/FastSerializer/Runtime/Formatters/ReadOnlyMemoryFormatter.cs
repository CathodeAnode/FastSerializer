using System;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct ReadOnlyMemoryFormatter<T, TFormatter> : IFormatter<ReadOnlyMemory<T>>
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref Writer writer, in ReadOnlyMemory<T> value)
        {
            new ArrayFormatter<T, TFormatter>().Serialize(ref writer, value.Span);
        }

        public void Deserialize(ref Reader reader, ref ReadOnlyMemory<T> value)
        {
            T[] array = Array.Empty<T>();
            new ArrayFormatter<T, TFormatter>().Deserialize(ref reader, ref array);
            value = array;
        }
    }
}
