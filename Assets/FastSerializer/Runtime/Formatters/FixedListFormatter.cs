using System;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(FixedList32Bytes<int>), typeof(int) })]
    public readonly struct FixedListFormatter<TList, TElement> : IFormatter<TList>
        where TList : unmanaged, INativeList<TElement>
        where TElement : unmanaged
    {
        public unsafe void Serialize(ref Writer writer, in TList value)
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

        public unsafe void Deserialize(ref Reader reader, ref TList value)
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
        public unsafe void Serialize(ref Writer writer, in TList value)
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

        public void Deserialize(ref Reader reader, ref TList value)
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

    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(FixedString32Bytes) })]
    public readonly struct FixedStringFormatter<T> : IFormatter<T>
        where T : unmanaged, INativeList<byte>, IUTF8Bytes
    {
        /// <exception cref="FastSerializerException">The byte count and UTF-8 data do not fit in the remaining buffer.</exception>
        public unsafe void Serialize(ref Writer writer, in T value)
        {
            fixed (T* ptr = &value)
            {
                int length = ptr->Length;
                Span<byte> bytes = writer.ReserveBytes(sizeof(int) + (long)length);
                BitConverter.TryWriteBytes(bytes, length);
                new ReadOnlySpan<byte>(ptr->GetUnsafePtr(), length).CopyTo(bytes.Slice(sizeof(int)));
            }
        }

        /// <exception cref="FastSerializerException">The length is invalid or the input is incomplete. The destination is unchanged.</exception>
        public unsafe void Deserialize(ref Reader reader, ref T value)
        {
            int length = reader.ReadUnmanaged<int>();
            if (length < 0 || length > value.Capacity)
            {
                ThrowHelper.ThrowInvalidLength(length, value.Capacity);
            }

            ReadOnlySpan<byte> bytes = reader.ReadBytes(length);
            if (!value.TryResize(length, NativeArrayOptions.UninitializedMemory))
            {
                ThrowHelper.ThrowInvalidLength(length, value.Capacity);
            }

            fixed (T* ptr = &value)
            {
                bytes.CopyTo(new Span<byte>(ptr->GetUnsafePtr(), length));
            }
        }
    }
}
