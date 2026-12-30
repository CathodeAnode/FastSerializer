using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class NativeCollectionTests
    {
        [Test]
        public void FixedStringSharesTheFixedByteListFormat()
        {
            Writer writer = new(stackalloc byte[32]);
            FixedString32Bytes text = new("À🚀");
            Serializer.Serialize(ref writer, text);
            FixedList32Bytes<byte> bytes = default;
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref bytes);
            Assert.AreEqual(text.Length, bytes.Length);
            Assert.AreEqual(sizeof(int) + text.Length, writer.WrittenCount);

            Writer copy = new(stackalloc byte[32]);
            Serializer.Serialize(ref copy, bytes);
            Reader input = new(copy.WrittenSpan);
            FixedString64Bytes destination = new("previous value");
            Serializer.Deserialize(ref input, ref destination);
            Assert.AreEqual(text.ToString(), destination.ToString());
        }

        [Test]
        public void FixedListUsesActiveElementsAndRejectsExcessCapacity()
        {
            FixedList32Bytes<int> source = default;
            while (source.Length < source.Capacity)
            {
                source.Add(source.Length + 1);
            }

            Writer writer = new(stackalloc byte[64]);
            Serializer.Serialize(ref writer, source);
            Assert.AreEqual(sizeof(int) * (source.Length + 1), writer.WrittenCount);
            FixedList128Bytes<int> destination = default;
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref destination);
            CollectionAssert.AreEqual(source, destination);
            int length = source.Capacity + 1;
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader invalid = new(BitConverter.GetBytes(length));
                Serializer.Deserialize(ref invalid, ref source);
            });
            Assert.AreEqual(source.Capacity, source.Length);
        }
    }
}
