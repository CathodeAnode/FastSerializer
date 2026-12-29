using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class DictionaryFormatterTests
    {
        [Test]
        public void ReusesDestinationAndDistinguishesEmptyFromNull()
        {
            DictionaryFormatter<int, long> formatter = default;
            Dictionary<int, long> source = new() { [1] = 2, [3] = 4 };
            Writer writer = new(stackalloc byte[128]);
            formatter.Serialize(ref writer, source);
            formatter.Serialize(ref writer, new Dictionary<int, long>());
            formatter.Serialize(ref writer, null);

            Dictionary<int, long> destination = new() { [7] = 8 };
            Dictionary<int, long> original = destination;
            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);
            Assert.AreSame(original, destination);
            CollectionAssert.AreEquivalent(source, destination);
            formatter.Deserialize(ref reader, ref destination);
            Assert.AreSame(original, destination);
            Assert.IsEmpty(destination);
            formatter.Deserialize(ref reader, ref destination);
            Assert.IsNull(destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ShortOutputLeavesBufferUnchanged()
        {
            Dictionary<int, int> source = new() { [1] = 2 };
            byte[] buffer = new byte[2 * sizeof(int)];
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new DictionaryFormatter<int, int>().Serialize(ref writer, source);
            });
            CollectionAssert.AreEqual(new byte[buffer.Length], buffer);
        }

        [TestCase(-2)]
        [TestCase(1)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidPayloadBeforeClearing(int count)
        {
            Dictionary<int, int> destination = new() { [1] = 42 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(BitConverter.GetBytes(count));
                new DictionaryFormatter<int, int>().Deserialize(ref reader, ref destination);
            });
            Assert.AreEqual(42, destination[1]);
        }

        [Test]
        public void RejectsDuplicateKeys()
        {
            byte[] bytes = new byte[32];
            Writer writer = new(bytes);
            writer.WriteUnmanaged(2);
            writer.WriteUnmanaged(new KeyValuePair<int, int>(1, 2));
            writer.WriteUnmanaged(new KeyValuePair<int, int>(1, 3));

            Assert.Throws<FastSerializerException>(() =>
            {
                Dictionary<int, int> destination = null;
                Reader reader = new(bytes);
                new DictionaryFormatter<int, int>().Deserialize(ref reader, ref destination);
            });
        }
    }
}
