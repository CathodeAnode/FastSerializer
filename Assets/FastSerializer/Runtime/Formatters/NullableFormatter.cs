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
}
