using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Serializes values using the managed formatter registry and a reusable pooled buffer.</summary>
    /// <remarks>
    /// Use one instance per concurrent operation. During a write, including sequence enumeration,
    /// nested writes, clearing and disposal on the same instance throw <see cref="InvalidOperationException"/>.
    /// In Burst jobs, call a generated type or concrete formatter directly.
    /// </remarks>
    public sealed partial class FastSerializer : IDisposable
    {
        private readonly SerializerBuffer _buffer;
        private bool _writing;

        // Burst requires a writer with unmanaged fields. Only the managed growth path resolves this handle.
        private GCHandle _bufferHandle;

        /// <summary>Sets the minimum size of the buffer rented on the first write.</summary>
        public FastSerializer(int initialCapacity = 4096)
        {
            _buffer = new SerializerBuffer(initialCapacity);
            _bufferHandle = GCHandle.Alloc(_buffer);
        }

        ~FastSerializer()
        {
            if (_bufferHandle.IsAllocated)
            {
                _bufferHandle.Free();
            }
        }

        /// <summary>Returns the current buffer to the pool.</summary>
        public void Dispose()
        {
            ThrowIfWriting();
            if (!_bufferHandle.IsAllocated)
            {
                return;
            }

            WrittenCount = 0;
            _bufferHandle.Free();
            _buffer.Dispose();
            GC.SuppressFinalize(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private FastSerializerWriter CreateWriter() => new(_buffer.Bytes, _bufferHandle);

        // Protect the buffer for the whole operation, including enumeration and stream callbacks.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void BeginWrite()
        {
            ThrowIfDisposed();
            ThrowIfWriting();
            _writing = true;
        }

        private void ThrowIfWriting()
        {
            if (_writing)
            {
                throw new InvalidOperationException("The serializer is already writing a value.");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void ThrowIfDisposed()
        {
            if (!_bufferHandle.IsAllocated)
            {
                throw new ObjectDisposedException(nameof(FastSerializer));
            }
        }
    }
}
