using System;
using System.Diagnostics.CodeAnalysis;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct ArrayFormatter<TElement> : IFormatter<TElement[]>
        where TElement : unmanaged
    {
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">The element count and array data do not fit in the remaining buffer.</exception>
        [ExcludeFromBurstCompatTesting("Managed array")]
        public void Serialize(ref Writer writer, in TElement[] value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            writer.WriteLengthPrefixedSpan<TElement>(value);
        }

        /// <exception cref="ArgumentException">The element count and span data do not fit in the remaining buffer.</exception>
        public void Serialize(ref Writer writer, ReadOnlySpan<TElement> value)
        {
            writer.WriteLengthPrefixedSpan(value);
        }

        /// <summary>Reuses the destination array only when its length exactly matches the serialized element count.</summary>
        /// <remarks>
        /// If <paramref name="value"/> is <see langword="null"/>, too short, or too long, the method assigns
        /// a new array of the exact length, using <see cref="Array.Empty{TElement}"/> for a count of zero.
        /// Other references to the original array see the new elements only when the array is reused.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The element count is incomplete.</exception>
        /// <exception cref="FastSerializerException">The element count is negative or the payload is incomplete.</exception>
        [ExcludeFromBurstCompatTesting("Managed array")]
        public void Deserialize(ref Reader reader, [AllowNull] ref TElement[] value)
        {
            int count = reader.ReadUnmanaged<int>();
            Reader payload = reader.ReadUnmanagedBlock<TElement>(count);

            if (value is null || value.Length != count)
            {
                value = count == 0 ? Array.Empty<TElement>() : new TElement[count];
            }

            payload.ReadUnmanagedSpan(value.AsSpan());
        }
    }
}
