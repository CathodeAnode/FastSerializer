using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class ListFormatterTests
    {
        [Test]
        public void CreatesListForDefaultDestination()
        {
            TestHelper.ConvertEqual<ListFormatter<int>, List<int>>(new List<int> { 4, 4, -8 });
        }

        [Test]
        public void ShortOutputLeavesBufferUnchanged()
        {
            List<int> source = new() { 1, 2 };
            byte[] buffer = new byte[2 * sizeof(int)];
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new ListFormatter<int>().Serialize(ref writer, source);
            });
            CollectionAssert.AreEqual(new byte[buffer.Length], buffer);
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(4095)]
        [TestCase(4096)]
        [TestCase(4097)]
        [TestCase(8195)]
        public void MatchesArrayBytesAndReusesDestination(int count)
        {
            List<int> source = new(count + 10);
            for (int i = 0; i < count; i++)
            {
                source.Add(i * 3);
            }

            byte[] buffer = new byte[sizeof(int) * (count + 1)];
            byte[] expected = new byte[buffer.Length];
            Writer writer = new(buffer);
            Writer arrayWriter = new(expected);
            ListFormatter<int> formatter = default;
            formatter.Serialize(ref writer, source);
            new ArrayFormatter<int>().Serialize(ref arrayWriter, source.ToArray());
            Assert.AreEqual(buffer.Length, writer.WrittenCount);
            CollectionAssert.AreEqual(expected, buffer);

            List<int> original = new(8) { -1 };
            List<int> destination = original;
            Reader reader = new(expected);
            formatter.Deserialize(ref reader, ref destination);

            Assert.AreSame(original, destination);
            Assert.GreaterOrEqual(destination.Capacity, 8);
            CollectionAssert.AreEqual(source, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(0)]
        [TestCase(3)]
        public void TruncatedCountLeavesListIntact(int byteCount)
        {
            List<int> destination = new() { 7 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(new byte[byteCount]);
                new ListFormatter<int>().Deserialize(ref reader, ref destination);
            });
            CollectionAssert.AreEqual(new[] { 7 }, destination);
        }

        [Test]
        public void TruncatedInputLeavesListIntact()
        {
            List<int> destination = new() { 7 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(BitConverter.GetBytes(1));
                new ListFormatter<int>().Deserialize(ref reader, ref destination);
            });
            CollectionAssert.AreEqual(new[] { 7 }, destination);
        }

        [Test]
        public void NullRoundTripsAsNegativeOne()
        {
            byte[] buffer = new byte[sizeof(int)];
            Writer writer = new(buffer);
            ListFormatter<int> formatter = default;
            List<int> source = null;
            formatter.Serialize(ref writer, source);

            Assert.AreEqual(sizeof(int), writer.WrittenCount);
            Assert.AreEqual(-1, BitConverter.ToInt32(buffer));

            List<int> destination = new() { 7 };
            Reader reader = new(buffer);
            formatter.Deserialize(ref reader, ref destination);

            Assert.IsNull(destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void NegativeCountBelowMinusOneThrowsWithoutModifyingDestination()
        {
            List<int> destination = new() { 7 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(BitConverter.GetBytes(-2));
                new ListFormatter<int>().Deserialize(ref reader, ref destination);
            });
            CollectionAssert.AreEqual(new[] { 7 }, destination);
        }
    }
}
