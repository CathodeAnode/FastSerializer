using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int), typeof(UnmanagedFormatter<int>) })]
    public readonly struct NativeReferenceFormatter<T, TFormatter> : IFormatter<NativeReference<T>>
        where T : unmanaged
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeReference<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native reference before serialization.");
            }

            default(TFormatter).Serialize(ref writer, value.Value);
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeReference<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native reference before deserialization.");
            }

            T item = value.Value;
            default(TFormatter).Deserialize(ref reader, ref item);
            value.Value = item;
        }
    }
}
