using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct NullableFormatter<T> : IFormatter<Nullable<T>>
        where T : unmanaged
    {
        public void Serialize(ref Writer writer, in Nullable<T> value)
        {
            bool hasValue = value.HasValue;
            writer.WriteUnmanaged(hasValue);
            if (!hasValue)
                return;

            writer.WriteUnmanaged(value.GetValueOrDefault());
        }

        public void Deserialize(ref Reader reader, ref Nullable<T> value)
        {
            bool hasValue = reader.ReadUnmanaged<bool>();
            if (!hasValue)
            {
                value = null;
                return;
            }

            value = reader.ReadUnmanaged<T>();
        }
    }

    public readonly struct NullableFormatter<T, TFormatter> : IFormatter<T?>
        where T : struct
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref Writer writer, in T? value)
        {
            writer.WriteUnmanaged(value.HasValue);
            if (value.HasValue)
            {
                default(TFormatter).Serialize(ref writer, value.GetValueOrDefault());
            }
        }

        public void Deserialize(ref Reader reader, ref T? value)
        {
            if (!reader.ReadUnmanaged<bool>())
            {
                value = null;
                return;
            }

            T item = value.GetValueOrDefault();
            default(TFormatter).Deserialize(ref reader, ref item);
            value = item;
        }
    }
}
