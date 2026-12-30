using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class NativeCollectionTests
    {
        [Test]
        public void ResolvesNativeFormatters()
        {
            Assert.IsInstanceOf<NativeArrayFormatter<int>>(FormatterProvider.Get<NativeArray<int>>());
            Assert.IsInstanceOf<NativeSliceFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeSlice<int>>());
            Assert.IsInstanceOf<NativeQueueFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeQueue<int>>());
            Assert.IsInstanceOf<NativeReferenceFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeReference<int>>());
            Assert.IsInstanceOf<NativeHashSetFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeHashSet<int>>());
            Assert.IsInstanceOf<NativeParallelHashSetFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeParallelHashSet<int>>());
        }

        [Test]
        public void NativeArrayMustBeCreatedWithMatchingLength()
        {
            NativeArray<int> destination = default;
            byte[] bytes = BitConverter.GetBytes(2);
            Assert.Throws<InvalidOperationException>(() =>
            {
                Reader reader = new(bytes);
                Serializer.Deserialize(ref reader, ref destination);
            });

            destination = new NativeArray<int>(1, Allocator.Temp);
            try
            {
                destination[0] = 99;
                Assert.Throws<FastSerializerException>(() =>
                {
                    Reader reader = new(bytes);
                    Serializer.Deserialize(ref reader, ref destination);
                });
                Assert.AreEqual(99, destination[0]);
            }
            finally
            {
                destination.Dispose();
            }
        }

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

        [Test]
        public void SlicePreservesStrideAndSurroundingElements()
        {
            using NativeArray<TestPoint> points = new(new[]
            {
                new TestPoint { X = 1, Y = 2 },
                new TestPoint { X = 3, Y = 4 }
            }, Allocator.Temp);
            NativeSlice<int> slice = new NativeSlice<TestPoint>(points).SliceWithStride<int>(sizeof(int));
            Writer writer = new(stackalloc byte[12]);
            Serializer.Serialize(ref writer, slice);
            NativeSlice<int> target = new NativeSlice<TestPoint>(points).SliceWithStride<int>(0);
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref target);
            Assert.AreEqual(2, points[0].X);
            Assert.AreEqual(4, points[1].X);
            Assert.AreEqual(2, points[0].Y);
            Assert.AreEqual(4, points[1].Y);
        }
    }
}
