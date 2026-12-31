using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility]
    public readonly struct NativeBitArrayFormatter : IFormatter<NativeBitArray>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeBitArray value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the bit array before serialization.");
            }

            int length = value.Length;
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (length + 7L) / 8);
            BitConverter.TryWriteBytes(bytes, length);
            Span<byte> payload = bytes.Slice(sizeof(int));
            for (int i = 0; i < payload.Length; i++)
            {
                int offset = i * 8;
                payload[i] = (byte)value.GetBits(offset, Math.Min(8, length - offset));
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeBitArray value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the bit array before deserialization.");
            }

            int length = reader.ReadUnmanaged<int>();
            if (length < 0)
            {
                ThrowHelper.ThrowNegativeLength(length);
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((length + 7L) / 8);
            value.Resize(length);
            for (int i = 0; i < bytes.Length; i++)
            {
                int offset = i * 8;
                value.SetBits(offset, bytes[i], Math.Min(8, length - offset));
            }
        }
    }
}
