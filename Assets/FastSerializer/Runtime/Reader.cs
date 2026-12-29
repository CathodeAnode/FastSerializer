using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    [GenerateTestsForBurstCompatibility]
    public ref struct Reader
    {
        private readonly ReadOnlySpan<byte> _source;

        /// <summary>Starts reading at the beginning of the source.</summary>
        public Reader(ReadOnlySpan<byte> source)
        {
            _source = source;
            Consumed = 0;
        }

        /// <summary>Number of bytes read so far.</summary>
        public int Consumed { get; private set; }

        /// <summary>Number of unread bytes.</summary>
        public readonly int Remaining => _source.Length - Consumed;

        /// <exception cref="FastSerializerException">Too few bytes remain to read the value.</exception>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public unsafe T ReadUnmanaged<T>()
            where T : unmanaged
        {
            // Copy into an aligned local even when the serialized value starts at an odd offset.
            T value;
            ReadBytes(sizeof(T)).CopyTo(new Span<byte>(&value, sizeof(T)));
            return value;
        }

        /// <summary>Returns the requested bytes and advances the reader.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The count exceeds the remaining bytes.</exception>
        public ReadOnlySpan<byte> ReadBytes(long count)
        {
            if (count < 0)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(count));
            }

            if (count > Remaining)
            {
                ThrowHelper.ThrowInsufficientBuffer(count, Remaining);
            }

            ReadOnlySpan<byte> bytes = _source.Slice(Consumed, (int)count);
            Consumed += bytes.Length;
            return bytes;
        }
    }
}
