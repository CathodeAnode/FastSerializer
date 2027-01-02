using System;

namespace CathodeAnode.FastSerializer
{
    public sealed partial class FastSerializer
    {
        /// <summary>Current buffer size in bytes, or zero before the first write.</summary>
        public int Capacity => _buffer.Bytes.Length;

        /// <summary>Size in bytes of the last serialized value.</summary>
        public int WrittenCount { get; private set; }

        /// <summary>Valid until the next serialization, clear or disposal.</summary>
        public ReadOnlySpan<byte> WrittenSpan => new(_buffer.Bytes, 0, WrittenCount);

        /// <summary>Serializes one value into the serializer's buffer.</summary>
        public void Serialize<T>(in T value)
        {
            BeginWrite();
            try
            {
                WrittenCount = 0;
                FastSerializerWriter writer = CreateWriter();
                Serialize(ref writer, in value);
                WrittenCount = writer.WrittenCount;
            }
            finally
            {
                _writing = false;
            }
        }

        /// <summary>Reads one value from the serializer's buffer.</summary>
        public T? Deserialize<T>()
        {
            T? value = default;
            Deserialize(ref value);
            return value;
        }

        /// <summary>Reads one value from the serializer's buffer, reusing the destination when possible.</summary>
        public void Deserialize<T>(ref T? value)
        {
            ThrowIfDisposed();
            FastSerializerReader reader = new(WrittenSpan);
            Deserialize(ref reader, ref value);
        }

        /// <summary>Resets the written count and retains the current capacity.</summary>
        public void Clear()
        {
            ThrowIfDisposed();
            ThrowIfWriting();
            WrittenCount = 0;
        }
    }
}
