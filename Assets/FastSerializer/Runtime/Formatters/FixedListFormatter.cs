using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(FixedList32Bytes<int>), typeof(int) })]
    public readonly struct FixedListFormatter<TList, TElement> : IFormatter<TList>
        where TList : unmanaged, INativeList<TElement>
        where TElement : unmanaged
    {
        public unsafe void Serialize(ref FastSerializerWriter writer, in TList value)
        {
            // Pin the actual list. Calling ElementAt on the readonly parameter would copy it.
            fixed (TList* list = &value)
            {
                int count = list->Length;
                if (count == 0)
                {
                    writer.WriteUnmanaged(0);
                    return;
                }

                fixed (TElement* first = &list->ElementAt(0))
                {
                    new ArrayFormatter<TElement>().Serialize(ref writer, new ReadOnlySpan<TElement>(first, count));
                }
            }
        }

        public unsafe void Deserialize(ref FastSerializerReader reader, ref TList value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0 || count > value.Capacity)
            {
                ThrowHelper.ThrowInvalidLength(count, value.Capacity);
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes((long)count * sizeof(TElement));
            // FixedString also writes its UTF-8 terminator when Length changes.
            value.Length = count;
            if (count == 0)
            {
                return;
            }

            fixed (TElement* first = &value.ElementAt(0))
            {
                bytes.CopyTo(new Span<byte>(first, bytes.Length));
            }
        }
    }

    public readonly struct FixedListFormatter<TList, T, TFormatter> : IFormatter<TList>
        where TList : unmanaged, INativeList<T>
        where T : unmanaged
        where TFormatter : struct, IFormatter<T>
    {
        public unsafe void Serialize(ref FastSerializerWriter writer, in TList value)
        {
            fixed (TList* list = &value)
            {
                int count = list->Length;
                writer.WriteUnmanaged(count);
                for (int i = 0; i < count; i++)
                {
                    default(TFormatter).Serialize(ref writer, in list->ElementAt(i));
                }
            }
        }

        public void Deserialize(ref FastSerializerReader reader, ref TList value)
        {
            int count = reader.ReadUnmanaged<int>();
            if (count < 0 || count > value.Capacity)
            {
                ThrowHelper.ThrowInvalidLength(count, value.Capacity);
            }

            int previous = value.Length;
            value.Length = count;
            for (int i = 0; i < count; i++)
            {
                ref T item = ref value.ElementAt(i);
                if (i >= previous)
                {
                    item = default;
                }
                default(TFormatter).Deserialize(ref reader, ref item);
            }
        }
    }
}
