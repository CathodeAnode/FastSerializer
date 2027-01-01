using System;
using System.Buffers;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Owns the current rental even when a formatter throws partway through a write.</summary>
    internal sealed class SerializerBuffer : IDisposable
    {
        // Array.MaxLength for byte arrays on Unity's .NET Standard profile.
        private const int MaxLength = 0x7FFFFFC7;
        private readonly int _initialCapacity;

        public byte[] Bytes { get; private set; } = Array.Empty<byte>();

        public SerializerBuffer(int initialCapacity)
        {
            if (initialCapacity < 0 || initialCapacity > MaxLength)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(initialCapacity));
            }

            _initialCapacity = initialCapacity;
        }

        public void Grow(int written, long additional)
        {
            if (additional > MaxLength - written)
            {
                ThrowHelper.ThrowMessage("The serialized value exceeds the maximum buffer size.");
            }

            int required = written + (int)additional;
            byte[] previous = Bytes;
            int capacity = previous.Length == 0
                ? _initialCapacity
                : (int)Math.Min(MaxLength, previous.Length * 2L);
            Bytes = ArrayPool<byte>.Shared.Rent(Math.Max(required, capacity));

            if (previous.Length != 0)
            {
                previous.AsSpan(0, written).CopyTo(Bytes);
                ArrayPool<byte>.Shared.Return(previous);
            }
        }

        public void Dispose()
        {
            if (Bytes.Length != 0)
            {
                ArrayPool<byte>.Shared.Return(Bytes);
                Bytes = Array.Empty<byte>();
            }
        }
    }
}
