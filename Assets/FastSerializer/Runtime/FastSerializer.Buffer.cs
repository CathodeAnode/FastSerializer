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

        /// <summary>Serializes one value. The returned view has the lifetime of <see cref="WrittenSpan"/>.</summary>
        public ReadOnlySpan<byte> Serialize<T>(in T value)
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

            return WrittenSpan;
        }

        /// <summary>Returns an independently owned copy of the serialized value.</summary>
        public byte[] SerializeToArray<T>(in T value) => Serialize(in value).ToArray();

        /// <summary>Reads one value directly from the supplied bytes.</summary>
        public T? Deserialize<T>(ReadOnlySpan<byte> source)
        {
            T? value = default;
            Deserialize(source, ref value);
            return value;
        }

        /// <summary>Reads one value, reusing the destination when possible.</summary>
        public void Deserialize<T>(ReadOnlySpan<byte> source, ref T? value)
        {
            ThrowIfDisposed();
            FastSerializerReader reader = new(source);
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
