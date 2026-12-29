using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace CathodeAnode.FastSerializer.Formatters
{
    public readonly struct CollectionFormatter<TCollection, TElement> : IFormatter<TCollection>
        where TCollection : ICollection<TElement>, new()
        where TElement : unmanaged
    {
        /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">The element count and collection data do not fit in the remaining buffer.</exception>
        public void Serialize(ref Writer writer, in TCollection value)
        {
            if (value is null)
            {
                ThrowHelper.ThrowArgumentNull(nameof(value));
            }

            // A custom collection may enumerate a different number of items than Count.
            // Publish the reserved bytes only when the collection fills the block.
            Writer output = writer;
            Writer payload = output.ReserveArray<TElement>(value.Count);
            foreach (TElement element in value)
            {
                payload.WriteUnmanaged(element);
            }

            if (payload.Remaining != 0)
            {
                ThrowHelper.ThrowMessage("The collection yielded fewer elements than its count.");
            }

            writer = output;
        }

        /// <summary>Clears and refills the existing collection, or creates one if <paramref name="value"/> is <see langword="null"/>.</summary>
        /// <remarks>
        /// A count of zero still clears the collection. Other references to the same collection see the changes.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">The element count is incomplete.</exception>
        /// <exception cref="FastSerializerException">The element count is negative or the payload is incomplete.</exception>
        /// <exception cref="NotSupportedException">The collection does not support clearing or adding elements.</exception>
        public void Deserialize(ref Reader reader, [AllowNull] ref TCollection value)
        {
            int count = reader.ReadUnmanaged<int>();
            Reader payload = reader.ReadUnmanagedBlock<TElement>(count);

            if (value is null)
            {
                value = new TCollection();
            }
            else
            {
                value.Clear();
            }

            for (int i = 0; i < count; i++)
            {
                value.Add(payload.ReadUnmanaged<TElement>());
            }
        }
    }
}
