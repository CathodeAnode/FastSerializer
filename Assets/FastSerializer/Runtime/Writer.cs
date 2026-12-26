using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Writes sequentially into a fixed-size, caller-owned buffer.</summary>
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

        /// <summary>Writes a value in native memory layout, including any padding.</summary>
        public unsafe void WriteUnmanaged<T>(in T value)
            where T : unmanaged
        {
            fixed (T* pointer = &value)
            {
                WriteBytes(new ReadOnlySpan<byte>(pointer, sizeof(T)));
            }
        }

        /// <summary>Copies bytes into the destination and advances the writer.</summary>
        /// <exception cref="ArgumentException">The bytes do not fit in the remaining space.</exception>
        public void WriteBytes(ReadOnlySpan<byte> bytes)
        {
            bytes.CopyTo(_destination.Slice(WrittenCount));
            WrittenCount += bytes.Length;
        }
    }
}
