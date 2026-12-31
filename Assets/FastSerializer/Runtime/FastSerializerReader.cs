using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    [GenerateTestsForBurstCompatibility]
    public ref struct FastSerializerReader
    {
        private readonly ReadOnlySpan<byte> _source;
        private int _consumed;

        /// <summary>Starts reading at the beginning of the source.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public FastSerializerReader(ReadOnlySpan<byte> source)
        {
            _source = source;
            _consumed = 0;
        }

        /// <summary>Number of bytes read so far.</summary>
        public readonly int Consumed => _consumed;

        /// <summary>Number of unread bytes.</summary>
        public readonly int Remaining => _source.Length - _consumed;

        /// <exception cref="FastSerializerException">Too few bytes remain to read the value.</exception>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe T ReadUnmanaged<T>()
            where T : unmanaged
        {
            int consumed = _consumed;
            int remaining = _source.Length - consumed;
            if ((uint)remaining < (uint)sizeof(T))
            {
                ThrowHelper.ThrowInsufficientBuffer(sizeof(T), remaining);
            }

#if NET8_0_OR_GREATER
            T value = Unsafe.ReadUnaligned<T>(ref Unsafe.Add(ref MemoryMarshal.GetReference(_source), consumed));
#else
            // Copy into an aligned local even when the serialized value starts at an odd offset.
            T value;
            fixed (byte* source = _source)
            {
                if (sizeof(T) == 1)
                {
                    *(byte*)&value = source[consumed];
                }
                else
                {
                    Buffer.MemoryCopy(source + consumed, &value, sizeof(T), sizeof(T));
                }
            }
#endif
            _consumed = consumed + sizeof(T);
            return value;
        }

        /// <summary>Reads an unmanaged value from a caller-verified offset within <paramref name="source"/>.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static unsafe T ReadAt<T>(ReadOnlySpan<byte> source, int offset)
            where T : unmanaged
        {
#if NET8_0_OR_GREATER
            return Unsafe.ReadUnaligned<T>(ref Unsafe.Add(ref MemoryMarshal.GetReference(source), offset));
#else
            T value;
            fixed (byte* pointer = source)
            {
                if (sizeof(T) == 1)
                {
                    *(byte*)&value = pointer[offset];
                }
                else
                {
                    Buffer.MemoryCopy(pointer + offset, &value, sizeof(T), sizeof(T));
                }
            }
            return value;
#endif
        }

        /// <summary>Returns the requested bytes and advances the reader.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The count exceeds the remaining bytes.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<byte> ReadBytes(int count)
        {
            int consumed = _consumed;
            int remaining = _source.Length - consumed;
            if ((uint)count > (uint)remaining)
            {
                ThrowInvalidCount(count, remaining);
            }

            _consumed = consumed + count;
            return _source.Slice(consumed, count);
        }

        /// <summary>Returns the requested bytes and advances the reader.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The count exceeds the remaining bytes.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<byte> ReadBytes(long count)
        {
            int consumed = _consumed;
            int remaining = _source.Length - consumed;
            if ((ulong)count > (ulong)(uint)remaining)
            {
                ThrowInvalidCount(count, remaining);
            }

            int length = (int)count;
            _consumed = consumed + length;
            return _source.Slice(consumed, length);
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
