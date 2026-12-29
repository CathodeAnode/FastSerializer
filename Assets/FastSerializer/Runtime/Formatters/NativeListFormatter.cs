using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct NativeListFormatter<TElement> : IFormatter<NativeList<TElement>>
        where TElement : unmanaged
    {
        /// <exception cref="InvalidOperationException">The list has not been created.</exception>
        /// <exception cref="ArgumentException">The element count and list data do not fit in the remaining buffer.</exception>
        public void Serialize(ref Writer writer, in NativeList<TElement> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native list before serialization.");
            }

            writer.WriteLengthPrefixedSpan(value.AsArray().AsReadOnlySpan());
        }

        /// <summary>Resizes the caller's list, reusing its allocation when capacity permits.</summary>
        /// <remarks>The caller chooses the allocator and remains responsible for disposing the list.</remarks>
        /// <exception cref="InvalidOperationException">The list has not been created.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The element count is incomplete.</exception>
        /// <exception cref="FastSerializerException">The element count is negative or the payload is incomplete.</exception>
        public void Deserialize(ref Reader reader, ref NativeList<TElement> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native list before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            Reader payload = reader.ReadUnmanagedBlock<TElement>(count);

            value.ResizeUninitialized(count);
            payload.ReadUnmanagedSpan(value.AsArray().AsSpan());
        }
    }
}
