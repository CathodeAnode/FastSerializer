using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class CollectionFormatterTests
    {
        [Test]
        public void RoundTripsAndReusesMutableCollection()
        {
            List<int> source = new() { 4, 4, -8 };
            SerializerAssert.RoundTrip<CollectionFormatter<List<int>, int>, List<int>>(
                source,
                equal: (e, a) => CollectionAssert.AreEqual(e, a));

            byte[] bytes = SerializerAssert.Write<ArrayFormatter<int>, int[]>(new[] { 5, 9 });
            LinkedList<int> original = new(new[] { 99 });
            LinkedList<int> destination = original;
            FastSerializerReader reader = new(bytes);
            new CollectionFormatter<LinkedList<int>, int>().Deserialize(ref reader, ref destination);

            Assert.AreSame(original, destination);
            CollectionAssert.AreEqual(new[] { 5, 9 }, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ReadsLinkedListIntoArray()
        {
            LinkedList<int> source = new(new[] { 2, 2, -4 });
            byte[] bytes = SerializerAssert.Write<CollectionFormatter<LinkedList<int>, int>, LinkedList<int>>(source);
            int[] destination = Array.Empty<int>();
            FastSerializerReader reader = new(bytes);
            new ArrayFormatter<int>().Deserialize(ref reader, ref destination);

            CollectionAssert.AreEqual(source, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void EnforcesAtomicityAndRejectsNull()
        {
            LinkedList<int> source = new(new[] { 1, 2 });
            SerializerAssert.AtomicShortWrite<CollectionFormatter<LinkedList<int>, int>, LinkedList<int>>(source);

            List<int> dirty = new() { 42 };
            SerializerAssert.AtomicTruncatedRead<CollectionFormatter<List<int>, int>, List<int>>(
                new List<int> { 1, 2 },
                dirty,
                actual => CollectionAssert.AreEqual(new[] { 42 }, actual));

            SerializerAssert.Throws<ArgumentNullException>(
                new byte[] { 1, 2, 3, 4 },
                (ref FastSerializerWriter w) => new CollectionFormatter<List<int>, int>().Serialize(ref w, null),
                "value");
        }

        [TestCase(-1)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidCountBeforeClearingDestination(int count)
        {
            byte[] buffer = new byte[sizeof(int) * 2];
            BitConverter.GetBytes(count).CopyTo(buffer, 0);
            List<int> destination = new() { 42 };
            SerializerAssert.RejectsRead<CollectionFormatter<List<int>, int>, List<int>>(
                buffer,
                destination,
                actual => CollectionAssert.AreEqual(new[] { 42 }, actual));
        }
    }
}
