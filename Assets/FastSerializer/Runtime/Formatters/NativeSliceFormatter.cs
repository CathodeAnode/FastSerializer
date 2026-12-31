using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int), typeof(UnmanagedFormatter<int>) })]
    public readonly struct NativeSliceFormatter<T, TFormatter> : IFormatter<NativeSlice<T>>
        where T : unmanaged
        where TFormatter : struct, IFormatter<T>
    {
        // A slice may select a single field from each element of a larger struct.
        public void Serialize(ref FastSerializerWriter writer, in NativeSlice<T> value)
        {
            if (value.Stride == 0)
            {
                throw new InvalidOperationException("Create the native slice before serialization.");
            }

            writer.WriteUnmanaged(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                default(TFormatter).Serialize(ref writer, value[i]);
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeSlice<T> value)
        {
            if (value.Stride == 0)
            {
                throw new InvalidOperationException("Create the native slice before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            if (count != value.Length)
            {
                ThrowHelper.ThrowMessage("The serialized length must match the destination slice length.");
            }

            for (int i = 0; i < count; i++)
            {
                T item = value[i];
                default(TFormatter).Deserialize(ref reader, ref item);
                value[i] = item;
            }
        }
    }
}
