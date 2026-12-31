using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer.Formatters
{
    /// <summary>Serializes strings as length-prefixed UTF-16 code units.</summary>
    public readonly struct Utf16StringFormatter : IFormatter<string?>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Serialize(ref FastSerializerWriter writer, in string? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            int length = value.Length;
            long payloadBytes = (long)length * sizeof(char);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + payloadBytes);
#if NET8_0_OR_GREATER
            ref byte destination = ref MemoryMarshal.GetReference(bytes);
            Unsafe.WriteUnaligned(ref destination, length);
            if (length > 0)
            {
                MemoryMarshal.AsBytes(value.AsSpan()).CopyTo(bytes.Slice(sizeof(int)));
            }
#else
            fixed (byte* destination = bytes)
            {
                Buffer.MemoryCopy(&length, destination, sizeof(int), sizeof(int));
                if (length > 0)
                {
                    fixed (char* source = value)
                    {
                        Buffer.MemoryCopy(source, destination + sizeof(int), payloadBytes, payloadBytes);
                    }
                }
            }
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void Deserialize(ref FastSerializerReader reader, ref string? value)
        {
            int length = reader.ReadUnmanaged<int>();

            if (length == -1)
            {
                value = null;
                return;
            }

            if (length < 0)
            {
                ThrowHelper.ThrowNegativeLength(length);
            }

            if (length == 0)
            {
                value = string.Empty;
                return;
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)length * sizeof(char));
            fixed (byte* source = bytes)
            {
                value = new string((char*)source, 0, length);
            }
        }
    }
}
