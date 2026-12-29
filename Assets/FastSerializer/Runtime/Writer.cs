using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    [GenerateTestsForBurstCompatibility]
    public ref struct Writer
    {
        private readonly Span<byte> _destination;

        /// <summary>Starts writing at the beginning of the destination.</summary>
        public Writer(Span<byte> destination)
        {
            _destination = destination;
            WrittenCount = 0;
        }

        /// <summary>Number of bytes written so far.</summary>
        public int WrittenCount { get; private set; }

        /// <summary>Number of bytes still available for writing.</summary>
        public readonly int Remaining => _destination.Length - WrittenCount;

        /// <summary>Returns a view of the written portion of the destination.</summary>
        public ReadOnlySpan<byte> WrittenSpan => _destination.Slice(0, WrittenCount);

        /// <exception cref="FastSerializerException">The value does not fit in the remaining space.</exception>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public unsafe void WriteUnmanaged<T>(in T value)
            where T : unmanaged
        {
            fixed (T* pointer = &value)
            {
                WriteBytes(new ReadOnlySpan<byte>(pointer, sizeof(T)));
            }
        }

        /// <summary>Copies bytes into the destination and advances the writer.</summary>
        /// <exception cref="FastSerializerException">The bytes do not fit in the remaining space.</exception>
        public void WriteBytes(ReadOnlySpan<byte> bytes)
        {
            bytes.CopyTo(ReserveBytes(bytes.Length));
        }

        /// <summary>Advances the writer and returns the reserved bytes for the caller to fill.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The count exceeds the remaining space.</exception>
        public Span<byte> ReserveBytes(long count)
        {
            if (count < 0)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(count));
            }

            if (count > Remaining)
            {
                ThrowHelper.ThrowInsufficientBuffer(count, Remaining);
            }

            Span<byte> bytes = _destination.Slice(WrittenCount, (int)count);
            WrittenCount += bytes.Length;
            return bytes;
        }
    }
}
