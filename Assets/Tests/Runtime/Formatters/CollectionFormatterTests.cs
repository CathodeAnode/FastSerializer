using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class CollectionFormatterTests
    {
        [Test]
        public void RoundTripsCollectionIntoDefaultDestination()
        {
            TestHelper.ConvertEqual<CollectionFormatter<List<int>, int>, List<int>>(new List<int> { 4, 4, -8 });
        }

        [Test]
        public void ReadsLinkedListIntoArray()
        {
            LinkedList<int> source = new(new[] { 2, 2, -4 });
            Span<byte> buffer = stackalloc byte[4 * sizeof(int)];
            Writer writer = new(buffer);
            new CollectionFormatter<LinkedList<int>, int>().Serialize(ref writer, source);

            int[] destination = Array.Empty<int>();
            Reader reader = new(writer.WrittenSpan);
            new ArrayFormatter<int>().Deserialize(ref reader, ref destination);

            CollectionAssert.AreEqual(source, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ReusesMutableCollectionAndReplacesContents()
        {
            Span<byte> buffer = stackalloc byte[16];
            Writer writer = new(buffer);
            new ArrayFormatter<int>().Serialize(ref writer, new[] { 5, 9 });

            LinkedList<int> original = new(new[] { 99 });
            LinkedList<int> destination = original;
            Reader reader = new(writer.WrittenSpan);
            new CollectionFormatter<LinkedList<int>, int>().Deserialize(ref reader, ref destination);

            Assert.AreSame(original, destination);
            CollectionAssert.AreEqual(new[] { 5, 9 }, destination);
        }

        [Test]
        public void ShortOutputLeavesBufferUnchanged()
        {
            LinkedList<int> source = new(new[] { 1, 2 });
            byte[] buffer = new byte[2 * sizeof(int)];
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new CollectionFormatter<LinkedList<int>, int>().Serialize(ref writer, source);
            });
            CollectionAssert.AreEqual(new byte[buffer.Length], buffer);
        }

        [TestCase(-1)]
        [TestCase(2)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidOrTruncatedPayloadBeforeClearingDestination(int count)
        {
            byte[] buffer = new byte[sizeof(int) * 2];
            BitConverter.GetBytes(count).CopyTo(buffer, 0);
            List<int> destination = new() { 42 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(buffer);
                new CollectionFormatter<List<int>, int>().Deserialize(ref reader, ref destination);
            });
            CollectionAssert.AreEqual(new[] { 42 }, destination);
        }
    }
}
