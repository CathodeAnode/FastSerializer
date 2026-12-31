using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class ListFormatterTests
    {
        [Test]
        public void Contract()
        {
            List<int> source = new() { 4, 4, -8 };
            SerializerAssert.RoundTripFramed<ListFormatter<int>, List<int>>(
                source,
                equal: (e, a) => CollectionAssert.AreEqual(e, a));
            SerializerAssert.AtomicShortWrite<ListFormatter<int>, List<int>>(source);

            List<int> dirty = new() { 7 };
            SerializerAssert.AtomicTruncatedRead<ListFormatter<int>, List<int>>(
                new List<int> { 1, 2 },
                dirty,
                actual => CollectionAssert.AreEqual(new[] { 7 }, actual));
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(4095)]
        [TestCase(4096)]
        [TestCase(4097)]
        [TestCase(8195)]
        public void MatchesArrayBytesAndReusesDestination(int count)
        {
            List<int> source = new(count);
            for (int i = 0; i < count; i++)
            {
                source.Add(i * 3);
            }

            int byteSize = sizeof(int) * (count + 1);
            byte[] actualBytes = SerializerAssert.Write<ListFormatter<int>, List<int>>(source, byteSize);
            byte[] expectedBytes = SerializerAssert.Write<ArrayFormatter<int>, int[]>(source.ToArray(), byteSize);
            CollectionAssert.AreEqual(expectedBytes, actualBytes);

            List<int> original = new(8) { -1 };
            List<int> destination = original;
            FastSerializerReader reader = new(expectedBytes);
            new ListFormatter<int>().Deserialize(ref reader, ref destination);

            Assert.AreSame(original, destination);
            if (count < 8)
            {
                Assert.GreaterOrEqual(destination.Capacity, 8);
            }
            CollectionAssert.AreEqual(source, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void NullRoundTripsAsMinusOne()
        {
            byte[] bytes = SerializerAssert.Write<ListFormatter<int>, List<int>>(null, sizeof(int));
            CollectionAssert.AreEqual(BitConverter.GetBytes(-1), bytes);
            Assert.IsNull(SerializerAssert.RoundTrip<ListFormatter<int>, List<int>>(null, new List<int> { 7 }));
        }

        [TestCase(-2)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidCountWithoutModifyingDestination(int count)
        {
            List<int> destination = new() { 7 };
            SerializerAssert.RejectsRead<ListFormatter<int>, List<int>>(
                BitConverter.GetBytes(count),
                destination,
                actual => CollectionAssert.AreEqual(new[] { 7 }, actual));
        }
    }
}
