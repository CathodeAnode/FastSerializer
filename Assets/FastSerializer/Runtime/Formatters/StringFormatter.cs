using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility]
    public readonly struct StringFormatter : IFormatter<string>
    {
        public void Serialize(ref Writer writer, in string value)
        {
            if (value is null)
            {
                writer.WriteUnmanaged(-1);
                return;
            }

            writer.WriteUnmanaged(value.Length);
            writer.WriteUnmanagedSpan(value.AsSpan());
        }

        public unsafe void Deserialize(ref Reader reader, ref string value)
        {
            int length = reader.ReadUnmanaged<int>();

            if (length == -1)
            {
                value = null;
                return;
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
                    int byteCount = destination.Length * sizeof(char);
                    fixed (char* target = destination)
                    {
                        new ReadOnlySpan<byte>((void*)state, byteCount)
                            .CopyTo(new Span<byte>(target, byteCount));
                    }
                });
            }
        }
    }
}
