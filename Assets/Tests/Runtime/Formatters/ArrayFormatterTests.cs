using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class ArrayFormatterTests
    {
        [Test]
        public void Contract()
        {
            SerializerAssert.RoundTrip<ArrayFormatter<int>, int[]>(
                Array.Empty<int>(),
                equal: (e, a) => CollectionAssert.AreEqual(e, a));
            SerializerAssert.RoundTrip<ArrayFormatter<TestPoint>, TestPoint[]>(
                new[] { new TestPoint { X = 1, Y = -2 }, new TestPoint { X = 7, Y = 42 } },
                equal: (e, a) => CollectionAssert.AreEqual(e, a));
            SerializerAssert.RoundTripFramed<ArrayFormatter<int>, int[]>(
                new[] { 42, -7 },
                Array.Empty<int>(),
                (e, a) => CollectionAssert.AreEqual(e, a));

            int[] source = { 1, 2 };
            long[] original = { 42, 7 };
            SerializerAssert.AtomicShortWrite<ArrayFormatter<int>, int[]>(source);
            SerializerAssert.AtomicTruncatedRead<ArrayFormatter<long>, long[]>(
                new long[] { 10, 20 },
                original,
                actual =>
                {
                    Assert.AreSame(original, actual);
                    CollectionAssert.AreEqual(new long[] { 42, 7 }, actual);
                });
        }

        [Test]
        public void ReadsNativeArraySpanIntoManagedArray()
        {
            using NativeArray<int> source = new(new[] { 4, -5 }, Allocator.Temp);
            FastSerializerWriter writer = new(stackalloc byte[3 * sizeof(int)]);
            ArrayFormatter<int> formatter = default;
            formatter.Serialize(ref writer, source.AsReadOnlySpan());

            int[] destination = Array.Empty<int>();
            FastSerializerReader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            CollectionAssert.AreEqual(new[] { 4, -5 }, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void RejectsOverflowAndNullBeforeWriting()
        {
            byte[] buffer = new byte[sizeof(int) + sizeof(long)];
            SerializerAssert.Throws<FastSerializerException>(
                buffer,
                (ref FastSerializerWriter w) =>
                {
                    long first = 42;
                    ReadOnlySpan<long> huge = MemoryMarshal.CreateReadOnlySpan(ref first, 536_870_913);
                    new ArrayFormatter<long>().Serialize(ref w, huge);
                });

            SerializerAssert.Throws<ArgumentNullException>(
                new byte[] { 1, 2, 3, 4 },
                (ref FastSerializerWriter w) => new ArrayFormatter<int>().Serialize(ref w, null),
                "value");
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(8)]
        public void ReadsListIntoArrayAndReusesMatchingLength(int destinationLength)
        {
            List<short> source = new() { 1, -2, 1 };
            FastSerializerWriter writer = new(stackalloc byte[sizeof(int) + 3 * sizeof(short) + 1]);
            new ListFormatter<short>().Serialize(ref writer, source);
            writer.WriteUnmanaged((byte)42);

            short[] original = new short[destinationLength];
            short[] destination = original;
            FastSerializerReader reader = new(writer.WrittenSpan);
            new ArrayFormatter<short>().Deserialize(ref reader, ref destination);

            CollectionAssert.AreEqual(source, destination);
            Assert.AreEqual(destinationLength == source.Count, ReferenceEquals(original, destination));
            Assert.AreEqual(42, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(-1)]
        [TestCase(536_870_912)]
        public void RejectsInvalidPayloadBeforeReplacingDestination(int count)
        {
            long[] original = { 42, 7 };
            SerializerAssert.RejectsRead<ArrayFormatter<long>, long[]>(
                BitConverter.GetBytes(count),
                original,
                actual =>
                {
                    Assert.AreSame(original, actual);
                    CollectionAssert.AreEqual(new long[] { 42, 7 }, actual);
                });
        }

        [Test]
        public void RejectsIncompleteCountBeforeAdvancing()
        {
            FastSerializerReader reader = new(new byte[sizeof(int) - 1]);
            int[] destination = null;
            SerializerAssert.Throws<FastSerializerException>(
                ref reader,
                (ref FastSerializerReader r) => new ArrayFormatter<int>().Deserialize(ref r, ref destination));
            Assert.AreEqual(0, reader.Consumed);
            Assert.IsNull(destination);
        }
    }
}
