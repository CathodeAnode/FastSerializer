using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility]
    public readonly struct FixedStringFormatter<T> : IFormatter<T>
        where T : unmanaged, INativeList<byte>, IUTF8Bytes
    {
        public unsafe void Serialize(ref Writer writer, in T value)
        {
            writer.WriteUnmanaged(value.Length);

            fixed (T* ptr = &value)
            {
                writer.WriteBytes(new ReadOnlySpan<byte>(ptr->GetUnsafePtr(), value.Length));
            }
        }

        public unsafe void Deserialize(ref Reader reader, ref T value)
        {
            int length = reader.ReadUnmanaged<int>();

            if (!value.TryResize(length))
                ThrowHelper.ThrowInvalidLength();

            reader.ReadBytes(length).CopyTo(new Span<byte>(value.GetUnsafePtr(), length));
        }
    }
}
