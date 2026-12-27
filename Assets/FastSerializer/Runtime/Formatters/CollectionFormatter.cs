using System;
using System.Collections.Generic;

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

            CollectionHelper<TElement>.WriteCount(ref writer, value.Count);
            foreach (TElement element in value)
            {
                writer.WriteUnmanaged(element);
            }
        }

        /// <summary>Clears and refills the existing collection, or creates one if <paramref name="value"/> is <see langword="null"/>.</summary>
        /// <remarks>
        /// A count of zero still clears the collection. Other references to the same collection see the changes.
        /// </remarks>
        /// <exception cref="FastSerializerException">The element count is negative or the input is incomplete.</exception>
        /// <exception cref="NotSupportedException">The collection does not support clearing or adding elements.</exception>
        public void Deserialize(ref Reader reader, ref TCollection value)
        {
            int count = CollectionHelper<TElement>.ReadCount(ref reader);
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
                value.Add(reader.ReadUnmanaged<TElement>());
            }
        }
    }
}
