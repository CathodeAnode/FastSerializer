using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    [GenerateTestsForBurstCompatibility]
    public ref struct FastSerializerWriter
    {
        private readonly Span<byte> _destination;
        private int _written;

        /// <summary>Starts writing at the beginning of the destination.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public FastSerializerWriter(Span<byte> destination)
        {
            _destination = destination;
            _written = 0;
        }

        /// <summary>Number of bytes written so far.</summary>
        public readonly int WrittenCount => _written;

        /// <summary>Number of bytes still available for writing.</summary>
        public readonly int Remaining => _destination.Length - _written;

        /// <summary>Returns a view of the written portion of the destination.</summary>
        public readonly ReadOnlySpan<byte> WrittenSpan => _destination.Slice(0, _written);

        /// <exception cref="FastSerializerException">The value does not fit in the remaining space.</exception>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void WriteUnmanaged<T>(in T value)
            where T : unmanaged
        {
            int written = _written;
            int remaining = _destination.Length - written;
            if ((uint)remaining < (uint)sizeof(T))
            {
                ThrowHelper.ThrowInsufficientBuffer(sizeof(T), remaining);
            }

#if NET8_0_OR_GREATER
            Unsafe.WriteUnaligned(ref Unsafe.Add(ref MemoryMarshal.GetReference(_destination), written), value);
#else
            fixed (byte* destination = _destination)
            {
                if (sizeof(T) == 1)
                {
                    T copy = value;
                    destination[written] = *(byte*)&copy;
                }
                else
                {
                    T copy = value;
                    Buffer.MemoryCopy(&copy, destination + written, sizeof(T), sizeof(T));
                }
            }
#endif
            _written = written + sizeof(T);
        }

        /// <summary>Writes an unmanaged value at a caller-verified offset within <paramref name="destination"/>.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe void WriteAt<T>(Span<byte> destination, int offset, in T value)
            where T : unmanaged
        {
#if NET8_0_OR_GREATER
            Unsafe.WriteUnaligned(ref Unsafe.Add(ref MemoryMarshal.GetReference(destination), offset), value);
#else
            fixed (byte* pointer = destination)
            {
                if (sizeof(T) == 1)
                {
                    T copy = value;
                    pointer[offset] = *(byte*)&copy;
                }
                else
                {
                    T copy = value;
                    Buffer.MemoryCopy(&copy, pointer + offset, sizeof(T), sizeof(T));
                }
            }
#endif
        }

        /// <summary>Copies bytes into the destination and advances the writer.</summary>
        /// <exception cref="FastSerializerException">The bytes do not fit in the remaining space.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteBytes(ReadOnlySpan<byte> bytes)
        {
            bytes.CopyTo(ReserveBytes(bytes.Length));
        }

        /// <summary>Advances the writer and returns the reserved bytes for the caller to fill.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The count exceeds the remaining space.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<byte> ReserveBytes(int count)
        {
            int written = _written;
            int remaining = _destination.Length - written;
            if ((uint)count > (uint)remaining)
            {
                ThrowInvalidCount(count, remaining);
            }

            _written = written + count;
            return _destination.Slice(written, count);
        }

        /// <summary>Advances the writer and returns the reserved bytes for the caller to fill.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The count exceeds the remaining space.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<byte> ReserveBytes(long count)
        {
            int written = _written;
            int remaining = _destination.Length - written;
            if ((ulong)count > (ulong)(uint)remaining)
            {
                ThrowInvalidCount(count, remaining);
            }

            int length = (int)count;
            _written = written + length;
            return _destination.Slice(written, length);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowInvalidCount(long count, int remaining)
        {
            if (count < 0)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(count));
            }

            ThrowHelper.ThrowInsufficientBuffer(count, remaining);
        }
    }
}
