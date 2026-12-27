using System;
using System.Runtime.InteropServices;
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

        public unsafe T ReadUnmanaged<T>()
            where T : unmanaged
        {
            return MemoryMarshal.Read<T>(ReadBytes(sizeof(T)));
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
