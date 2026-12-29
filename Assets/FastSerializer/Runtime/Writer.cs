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

        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public unsafe void WriteUnmanaged<T>(in T value)
            where T : unmanaged
        {
            fixed (T* pointer = &value)
            {
                WriteBytes(pointer, sizeof(T));
            }
        }

        /// <summary>Writes the elements in native layout, including padding, without a length prefix.</summary>
        /// <exception cref="ArgumentException">The elements do not fit in the remaining space.</exception>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public unsafe void WriteUnmanagedSpan<T>(ReadOnlySpan<T> values)
            where T : unmanaged
        {
            fixed (T* source = values)
            {
                WriteBytes(source, (long)values.Length * sizeof(T));
            }
        }

        /// <summary>Writes the element count and native-layout data together. Short buffers are left untouched.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        public void WriteLengthPrefixedSpan<T>(ReadOnlySpan<T> values)
            where T : unmanaged
        {
            Writer payload = ReserveArray<T>(values.Length);
            payload.WriteUnmanagedSpan(values);
        }

        // The returned writer is bounded to the payload, even when the parent has space for more values.
        internal unsafe Writer ReserveArray<T>(int count)
            where T : unmanaged
        {
            long byteCount = (long)count * sizeof(T);
            if (count < 0 || sizeof(int) + byteCount > Remaining)
            {
                ThrowHelper.ThrowArgument("The length and data do not fit in the remaining buffer.", nameof(count));
            }

            WriteUnmanaged(count);
            Span<byte> payload = _destination.Slice(WrittenCount, (int)byteCount);
            WrittenCount += payload.Length;
            return new Writer(payload);
        }

        private unsafe void WriteBytes(void* source, long count)
        {
            if (count < 0 || count > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            WriteBytes(new ReadOnlySpan<byte>(source, (int)count));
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
