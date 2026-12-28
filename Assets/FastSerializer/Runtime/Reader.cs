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

        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public unsafe T ReadUnmanaged<T>()
            where T : unmanaged
        {
            // Copy into an aligned local even when the serialized value starts at an odd offset.
            T value;
            ReadBytes(sizeof(T)).CopyTo(new Span<byte>(&value, sizeof(T)));
            return value;
        }

        /// <summary>Fills the entire destination in native layout without reading a length prefix.</summary>
        /// <exception cref="ArgumentOutOfRangeException">Too few bytes remain to fill the destination.</exception>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public unsafe void ReadUnmanagedSpan<T>(Span<T> destination)
            where T : unmanaged
        {
            ReadOnlySpan<byte> bytes = ReadBytes((long)destination.Length * sizeof(T));
            fixed (T* target = destination)
            {
                bytes.CopyTo(new Span<byte>(target, bytes.Length));
            }
        }

        /// <exception cref="ArgumentOutOfRangeException">The count exceeds the remaining bytes.</exception>
        public ReadOnlySpan<byte> ReadBytes(long count)
        {
            // Burst can omit checked arithmetic. Narrow only after verifying the span length fits.
            if (count < 0 || count > int.MaxValue)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(count));
            }

            return ReadBytes((int)count);
        }

        /// <exception cref="ArgumentOutOfRangeException">The count is negative or exceeds the remaining bytes.</exception>
        public ReadOnlySpan<byte> ReadBytes(int count)
        {
            ReadOnlySpan<byte> bytes = _source.Slice(Consumed, count);
            Consumed += count;
            return bytes;
        }
    }
}
