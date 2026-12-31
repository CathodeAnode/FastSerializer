using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct NativeArrayFormatter<T> : IFormatter<NativeArray<T>>
        where T : unmanaged
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeArray<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native array before serialization.");
            }

            new ArrayFormatter<T>().Serialize(ref writer, value.AsReadOnlySpan());
        }

        public unsafe void Deserialize(ref FastSerializerReader reader, ref NativeArray<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native array before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            if (count != value.Length)
            {
                ThrowHelper.ThrowMessage("The serialized length must match the destination array length.");
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * sizeof(T));
            bytes.CopyTo(new Span<byte>(value.GetUnsafePtr(), bytes.Length));
        }
    }

    public readonly struct NativeArrayFormatter<T, TFormatter> : IFormatter<NativeArray<T>>
        where T : unmanaged
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeArray<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native array before serialization.");
            }

            new ArrayFormatter<T, TFormatter>().Serialize(ref writer, value.AsReadOnlySpan());
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeArray<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native array before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            if (count != value.Length)
            {
                ThrowHelper.ThrowMessage("The serialized length must match the destination array length.");
            }

            Span<T> destination = value.AsSpan();
            for (int i = 0; i < count; i++)
            {
                default(TFormatter).Deserialize(ref reader, ref destination[i]);
            }
        }
    }
}
