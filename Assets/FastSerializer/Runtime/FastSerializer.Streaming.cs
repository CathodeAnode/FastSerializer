using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer
{
    public sealed partial class FastSerializer
    {
        /// <summary>Writes one serialized value at the current stream position. The caller owns the stream.</summary>
        public void Write<T>(Stream stream, in T value)
        {
            BeginWrite();
            try
            {
                ValidateStream(stream);
                FastSerializerWriter writer = CreateWriter();
                WriteValue(stream, ref writer, in value);
            }
            finally
            {
                _writing = false;
            }
        }

        /// <summary>Writes each value before requesting the next, using the same layout as consecutive static writes.</summary>
        public void SerializeStream<T>(Stream stream, IEnumerable<T> values)
        {
            BeginWrite();
            try
            {
                ValidateStream(stream);
                if (values is null)
                {
                    ThrowHelper.ThrowArgumentNull(nameof(values));
                }

                // Iterate arrays directly to avoid allocating an enumerator or copying large structs.
                if (values is T[] array)
                {
                    WriteValues(stream, new ReadOnlySpan<T>(array));
                    return;
                }

                FastSerializerWriter writer = CreateWriter();
                foreach (T value in values)
                {
                    WriteValue(stream, ref writer, in value);
                }
            }
            finally
            {
                _writing = false;
            }
        }

        /// <summary>Writes each item in a native list directly from its storage.</summary>
        /// <remarks>Keep the list alive and unchanged for the duration of the call.</remarks>
        public void SerializeStream<T>(Stream stream, NativeList<T> values) where T : unmanaged
        {
            BeginWrite();
            try
            {
                ValidateStream(stream);
                if (!values.IsCreated)
                {
                    ThrowHelper.ThrowArgument("Create the source list before streaming.", nameof(values));
                }

                WriteValues(stream, values.AsArray().AsReadOnlySpan());
            }
            finally
            {
                _writing = false;
            }
        }

        private void WriteValues<T>(Stream stream, ReadOnlySpan<T> values)
        {
            FastSerializerWriter writer = CreateWriter();
            foreach (ref readonly T value in values)
            {
                WriteValue(stream, ref writer, in value);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void WriteValue<T>(Stream stream, ref FastSerializerWriter writer, in T value)
        {
            // Publish the count only after both formatting and the stream write succeed.
            WrittenCount = 0;
            writer.RewindBuffer();
            Serialize(ref writer, in value);
            int count = writer.WrittenCount;
            stream.Write(_buffer.Bytes, 0, count);
            WrittenCount = count;
        }

        private static void ValidateStream(Stream stream)
        {
            if (stream is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(stream));
            }

            if (!stream.CanWrite)
            {
                ThrowHelper.ThrowArgument("The stream must be writable.", nameof(stream));
            }
        }
    }
}
