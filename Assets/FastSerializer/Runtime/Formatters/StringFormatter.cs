using System;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct StringFormatter : IFormatter<string?>
    {
        public void Serialize(ref Writer writer, in string? value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)value.Length * sizeof(char));
            BitConverter.TryWriteBytes(bytes, value.Length);
            MemoryMarshal.AsBytes(value.AsSpan()).CopyTo(bytes.Slice(sizeof(int)));
        }

        public unsafe void Deserialize(ref Reader reader, ref string? value)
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
                value = string.Create(length, (IntPtr)source, static (destination, state) =>
                {
                    Span<byte> target = MemoryMarshal.AsBytes(destination);
                    new ReadOnlySpan<byte>((void*)state, target.Length).CopyTo(target);
                });
            }
        }
    }
}
