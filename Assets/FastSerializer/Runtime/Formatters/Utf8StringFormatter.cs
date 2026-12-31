using System;
using System.Runtime.CompilerServices;
using System.Text;

namespace CathodeAnode.FastSerializer.Formatters
{
    /// <summary>Serializes strings as length-prefixed UTF-8 bytes.</summary>
    public readonly struct Utf8StringFormatter : IFormatter<string?>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Serialize(ref FastSerializerWriter writer, in string? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            if (value.Length == 0)
            {
                writer.WriteUnmanaged(0);
                return;
            }

            ReadOnlySpan<char> chars = value.AsSpan();
            int byteCount = Encoding.UTF8.GetByteCount(chars);
            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)byteCount);
            FastSerializerWriter.WriteAt(bytes, 0, in byteCount);
            Encoding.UTF8.GetBytes(chars, bytes.Slice(sizeof(int)));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deserialize(ref FastSerializerReader reader, ref string? value)
        {
            int byteCount = reader.ReadUnmanaged<int>();

            if (byteCount == -1)
            {
                value = null;
                return;
            }

            if (byteCount < 0)
            {
                ThrowHelper.ThrowNegativeLength(byteCount);
            }

            if (byteCount == 0)
            {
                value = string.Empty;
                return;
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes(byteCount);
            value = Encoding.UTF8.GetString(bytes);
        }
    }
}
