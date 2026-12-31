using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class NativeListFormatterTests
    {
        [Test]
        public void WritesOnlyActiveElements()
        {
            using NativeList<int> source = new(32, Allocator.Temp);
            source.Add(19);
            source.Add(-7);
            byte[] actual = SerializerAssert.Write<NativeListFormatter<int>, NativeList<int>>(source);
            byte[] expected = SerializerAssert.Write<ArrayFormatter<int>, int[]>(new[] { 19, -7 });
            CollectionAssert.AreEqual(expected, actual);
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(65)]
        public void ReadsArrayAndRetainsExistingCapacityWhenPossible(int count)
        {
            int[] source = new int[count];
            for (int i = 0; i < count; i++)
            {
                source[i] = i + 1;
            }

            byte[] bytes = SerializerAssert.Write<ArrayFormatter<int>, int[]>(source, sizeof(int) * (count + 1));
            using NativeList<int> destination = new(8, Allocator.Temp);
            destination.ResizeUninitialized(5);
            int capacity = destination.Capacity;
            FastSerializerReader reader = new(bytes);
            NativeList<int> target = destination;
            new NativeListFormatter<int>().Deserialize(ref reader, ref target);

            CollectionAssert.AreEqual(source, target.AsArray().ToArray());
            if (count <= capacity)
            {
                Assert.AreEqual(capacity, target.Capacity);
            }
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void RejectsUncreatedListWithoutChoosingAnAllocator()
        {
            NativeList<int> list = default;
            SerializerAssert.Throws<InvalidOperationException>(
                new byte[4],
                (ref FastSerializerWriter w) => new NativeListFormatter<int>().Serialize(ref w, list));

            FastSerializerReader reader = new(new byte[4]);
            SerializerAssert.Throws<InvalidOperationException>(
                ref reader,
                (ref FastSerializerReader r) => new NativeListFormatter<int>().Deserialize(ref r, ref list));
            Assert.IsFalse(list.IsCreated);
        }

        [Test]
        public void RejectsTruncatedPayloadBeforeResizing()
        {
            using NativeList<int> destination = new(Allocator.Temp);
            destination.Add(42);
            SerializerAssert.RejectsRead<NativeListFormatter<int>, NativeList<int>>(
                BitConverter.GetBytes(int.MaxValue),
                destination,
                actual => CollectionAssert.AreEqual(new[] { 42 }, actual.AsArray().ToArray()));
        }
    }
}
