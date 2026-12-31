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
            FastSerializerWriter writer = new(stackalloc byte[128]);
            formatter.Serialize(ref writer, source);
            formatter.Serialize(ref writer, new Dictionary<int, long>());
            formatter.Serialize(ref writer, null);

            Dictionary<int, long> destination = new() { [7] = 8 };
            Dictionary<int, long> original = destination;
            FastSerializerReader reader = new(writer.WrittenSpan);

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
        public void EnforcesAtomicity()
        {
            Dictionary<int, int> source = new() { [1] = 2 };
            Dictionary<int, int> dirty = new() { [1] = 42 };

            SerializerAssert.AtomicShortWrite<DictionaryFormatter<int, int>, Dictionary<int, int>>(source);
            SerializerAssert.AtomicTruncatedRead<DictionaryFormatter<int, int>, Dictionary<int, int>>(
                source,
                dirty,
                actual => Assert.AreEqual(42, actual[1]));
        }

        [TestCase(-2)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidPayloadBeforeClearing(int count)
        {
            Dictionary<int, int> destination = new() { [1] = 42 };
            SerializerAssert.RejectsRead<DictionaryFormatter<int, int>, Dictionary<int, int>>(
                BitConverter.GetBytes(count),
                destination,
                actual => Assert.AreEqual(42, actual[1]));
        }

        [Test]
        public void RejectsDuplicateKeys()
        {
            FastSerializerWriter writer = new(stackalloc byte[32]);
            writer.WriteUnmanaged(2);
            writer.WriteUnmanaged(new KeyValuePair<int, int>(1, 2));
            writer.WriteUnmanaged(new KeyValuePair<int, int>(1, 3));

            SerializerAssert.RejectsRead<DictionaryFormatter<int, int>, Dictionary<int, int>>(
                writer.WrittenSpan,
                null);
        }
    }
}
