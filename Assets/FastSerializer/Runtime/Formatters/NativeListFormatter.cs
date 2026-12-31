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
        public void Serialize(ref FastSerializerWriter writer, in NativeList<TElement> value)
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
        public unsafe void Deserialize(ref FastSerializerReader reader, ref NativeList<TElement> value)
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

    public readonly struct NativeListFormatter<T, TFormatter> : IFormatter<NativeList<T>>
        where T : unmanaged
        where TFormatter : struct, IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in NativeList<T> value)
        {
            if (!value.IsCreated)
            {
                throw new InvalidOperationException("Create the native list before serialization.");
            }

            new ArrayFormatter<T, TFormatter>().Serialize(ref writer, value.AsArray().AsReadOnlySpan());
        }

        public void Deserialize(ref FastSerializerReader reader, ref NativeList<T> value)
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

            int reused = Math.Min(count, value.Length);
            value.ResizeUninitialized(reused);
            for (int i = 0; i < reused; i++)
            {
                default(TFormatter).Deserialize(ref reader, ref value.ElementAt(i));
            }

            for (int i = reused; i < count; i++)
            {
                T item = default;
                default(TFormatter).Deserialize(ref reader, ref item);
                value.Add(item);
            }
        }
    }
}
