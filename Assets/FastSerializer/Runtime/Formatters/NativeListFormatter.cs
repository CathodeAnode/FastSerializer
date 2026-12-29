using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct NativeListFormatter<TElement> : IFormatter<NativeList<TElement>>
        where TElement : unmanaged
    {
        /// <exception cref="InvalidOperationException">The list has not been created.</exception>
        /// <exception cref="FastSerializerException">The element count and list data do not fit in the remaining buffer.</exception>
        public void Serialize(ref Writer writer, in NativeList<TElement> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native list before serialization.");
            }

            new ArrayFormatter<TElement>().Serialize(ref writer, value.AsArray().AsReadOnlySpan());
        }

        /// <summary>Resizes the caller's list, reusing its allocation when capacity permits.</summary>
        /// <remarks>The caller chooses the allocator and remains responsible for disposing the list.</remarks>
        /// <exception cref="InvalidOperationException">The list has not been created.</exception>
        /// <exception cref="FastSerializerException">The element count is negative or the input is incomplete.</exception>
        public unsafe void Deserialize(ref Reader reader, ref NativeList<TElement> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native list before deserialization.");
            }

            int count = reader.ReadUnmanaged<int>();
            if (count < 0)
            {
                ThrowHelper.ThrowNegativeLength(count);
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * sizeof(TElement));

            value.ResizeUninitialized(count);
            bytes.CopyTo(new Span<byte>(value.GetUnsafePtr(), bytes.Length));
        }
    }
}
