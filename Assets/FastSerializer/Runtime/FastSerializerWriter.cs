using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Writes sequentially into a span, a serializer-owned buffer or a native list.</summary>
    /// <remarks>Finish using each returned span before writing again. Growth can replace the backing storage.</remarks>
    [GenerateTestsForBurstCompatibility]
    public ref struct FastSerializerWriter
    {
        // Native lists grow through ReserveSlow. Never cache a span across list resizes.
        private Span<byte> _destination;
        private readonly GCHandle _bufferHandle;
        private NativeList<byte> _list;
        private int _written;

        /// <summary>Starts writing at the beginning of the destination.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public FastSerializerWriter(Span<byte> destination)
            : this(destination, default) { }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal FastSerializerWriter(Span<byte> destination, GCHandle bufferHandle)
        {
            this = default;
            _destination = destination;
            _bufferHandle = bufferHandle;
        }

        /// <summary>Appends to an existing list. The caller retains ownership.</summary>
        public FastSerializerWriter(NativeList<byte> destination)
        {
            if (!destination.IsCreated)
            {
                throw new InvalidOperationException("Create the destination list before writing.");
            }

            this = default;
            _list = destination;
        }

        /// <summary>Total bytes, including any bytes already present in the list.</summary>
        public readonly int WrittenCount => _list.IsCreated ? _list.Length : _written;

        // Start the next streamed value while retaining any growth of the serializer's buffer.
        internal void RewindBuffer() => _written = 0;

        /// <summary>Number of bytes available before growth is required.</summary>
        public readonly int Remaining => _list.IsCreated ? _list.Capacity - _list.Length : _destination.Length - _written;

        /// <summary>Returns the written portion, including any bytes already present in the list.</summary>
        public readonly unsafe ReadOnlySpan<byte> WrittenSpan => _list.IsCreated
            ? new ReadOnlySpan<byte>(_list.GetUnsafeReadOnlyPtr(), _list.Length)
            : _destination.Slice(0, _written);

        /// <summary>Writes one unmanaged value in its native layout.</summary>
        [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public unsafe void WriteUnmanaged<T>(in T value)
            where T : unmanaged
        {
            int written = _written;
            if (sizeof(T) > _destination.Length - written)
            {
                // Growth can invalidate a reference into the current buffer.
                T copy = value;
                WriteAt(ReserveSlow(sizeof(T)), 0, in copy);
                return;
            }

            WriteAt(_destination, written, in value);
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
        /// <exception cref="FastSerializerException">The requested bytes exceed the available buffer or maximum length.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteBytes(ReadOnlySpan<byte> bytes)
        {
            // A self-append can move the source when the buffer grows.
            if (bytes.Length > Remaining && WrittenSpan.Overlaps(bytes, out int offset))
            {
                Span<byte> appended = ReserveBytes(bytes.Length);
                WrittenSpan.Slice(offset, bytes.Length).CopyTo(appended);
                return;
            }

            bytes.CopyTo(ReserveBytes(bytes.Length));
        }

        /// <summary>Advances the writer and returns the reserved bytes for the caller to fill.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The requested bytes exceed the available buffer or maximum length.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<byte> ReserveBytes(int count) => ReserveBytes((long)count);

        /// <summary>Advances the writer and returns the reserved bytes for the caller to fill.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The count is negative.</exception>
        /// <exception cref="FastSerializerException">The requested bytes exceed the available buffer or maximum length.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<byte> ReserveBytes(long count)
        {
            int written = _written;
            // An unsigned comparison also sends negative counts to validation.
            if ((ulong)count > (uint)(_destination.Length - written))
            {
                return ReserveSlow(count);
            }

            _written = written + (int)count;
            return _destination.Slice(written, (int)count);
        }

        private Span<byte> ReserveSlow(long count)
        {
            if (count < 0)
            {
                ThrowHelper.ThrowArgumentOutOfRange(nameof(count));
            }

            if (_list.IsCreated)
            {
                return AppendBytes(count);
            }

            GrowManagedBuffer(count);
            if (count > _destination.Length - _written)
            {
                ThrowHelper.ThrowInsufficientBuffer(count, _destination.Length - _written);
            }

            Span<byte> bytes = _destination.Slice(_written, (int)count);
            _written += (int)count;
            return bytes;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private unsafe Span<byte> AppendBytes(long count)
        {
            int start = _list.Length;
            if (count > int.MaxValue - start)
            {
                ThrowHelper.ThrowMessage("The serialized value exceeds the maximum native list length.");
            }

            // Resize first so Unity invalidates earlier list views and the pointer below is current.
            _list.ResizeUninitialized(start + (int)count);
            return new Span<byte>(_list.GetUnsafePtr() + start, (int)count);
        }

        // Burst writers always use caller-supplied memory.
        [BurstDiscard]
        private void GrowManagedBuffer(long count)
        {
            if (_bufferHandle.IsAllocated)
            {
                SerializerBuffer buffer = (SerializerBuffer)_bufferHandle.Target;
                buffer.Grow(_written, count);
                _destination = buffer.Bytes;
            }
        }
    }
}
