using System;

namespace CathodeAnode.FastSerializer.Formatters
{
    internal static class CollectionHelper<TElement>
        where TElement : unmanaged
    {
        internal static unsafe void WriteCount(ref Writer writer, int count)
        {
            if (count < 0 || sizeof(int) + (long)count * sizeof(TElement) > writer.Remaining)
            {
                throw new ArgumentException("The collection does not fit in the remaining buffer.", nameof(writer));
            }

            writer.WriteUnmanaged(count);
        }

        internal static unsafe int ReadCount(ref Reader reader, int maxCount = int.MaxValue)
        {
            if (reader.Remaining < sizeof(int))
            {
                ThrowHelper.ThrowInsufficientBuffer(sizeof(int), reader.Remaining);
            }

            int count = reader.ReadUnmanaged<int>();
            if (count < 0 || count > maxCount)
            {
                ThrowHelper.ThrowInvalidLength(count, maxCount);
            }

            // Validate the entire payload before allocating or changing the destination.
            long bytes = (long)count * sizeof(TElement);
            if (bytes > reader.Remaining)
            {
                ThrowHelper.ThrowInsufficientBuffer(bytes, reader.Remaining);
            }

            return count;
        }
    }
}
