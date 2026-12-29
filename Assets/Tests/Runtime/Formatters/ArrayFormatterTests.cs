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
        public void RoundTripsArraysIntoDefaultDestinations()
        {
            TestHelper.ConvertEqual<ArrayFormatter<int>, int[]>(Array.Empty<int>());
            TestHelper.ConvertEqual<ArrayFormatter<TestPoint>, TestPoint[]>(
                new[] { new TestPoint { X = 1, Y = -2 }, new TestPoint { X = 7, Y = 42 } });
        }

        [Test]
        public void RoundTripsAtOddOffsetAndLeavesNextValueUnread()
        {
            ArrayFormatter<int> formatter = default;
            Writer writer = new(stackalloc byte[2 + 3 * sizeof(int)]);
            writer.WriteUnmanaged((byte)1);
            formatter.Serialize(ref writer, new[] { 42, -7 });
            writer.WriteUnmanaged((byte)9);

            Reader reader = new(writer.WrittenSpan);
            int[] destination = Array.Empty<int>();
            Assert.AreEqual(1, reader.ReadUnmanaged<byte>());
            formatter.Deserialize(ref reader, ref destination);
            CollectionAssert.AreEqual(new[] { 42, -7 }, destination);
            Assert.AreEqual(9, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void RejectsOverflowBeforeWritingCount()
        {
            long first = 42;
            ReadOnlySpan<long> source = MemoryMarshal.CreateReadOnlySpan(ref first, 536_870_913);
            byte[] buffer = new byte[sizeof(int) + sizeof(long)];
            Writer writer = new(buffer);
            try
            {
                new ArrayFormatter<long>().Serialize(ref writer, source);
                Assert.Fail("The byte count must not wrap to eight.");
            }
            catch (FastSerializerException)
            {
                Assert.AreEqual(0, writer.WrittenCount);
                CollectionAssert.AreEqual(new byte[buffer.Length], buffer);
            }
        }

        [Test]
        public void ReadsNativeArraySpanIntoManagedArray()
        {
            using NativeArray<int> source = new(new[] { 4, -5 }, Allocator.Temp);
            int[] destination = Array.Empty<int>();
            ArrayFormatter<int> formatter = default;
            Span<byte> buffer = stackalloc byte[3 * sizeof(int)];
            Writer writer = new(buffer);
            formatter.Serialize(ref writer, source.AsReadOnlySpan());

            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            CollectionAssert.AreEqual(new[] { 4, -5 }, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void RejectsNullArraysAndCollectionsBeforeWritingCount()
        {
            AssertRejectsNull(new ArrayFormatter<int>());
            AssertRejectsNull(new CollectionFormatter<List<int>, int>());
        }

        private static void AssertRejectsNull<T>(IFormatter<T> formatter) where T : class
        {
            byte[] buffer = { 1, 2, 3, 4 };
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
            {
                Writer writer = new(buffer);
                formatter.Serialize(ref writer, null!);
            });
            Assert.AreEqual("value", error.ParamName);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, buffer);
        }

        [TestCase(0)]
        [TestCase(3)]
        [TestCase(8)]
        public void ReadsListIntoArrayAndLeavesNextValueUnread(int destinationLength)
        {
            List<short> source = new() { 1, -2, 1 };
            Span<byte> buffer = stackalloc byte[sizeof(int) + 3 * sizeof(short) + 1];
            Writer writer = new(buffer);
            new ListFormatter<short>().Serialize(ref writer, source);
            writer.WriteUnmanaged((byte)42);

            short[] original = new short[destinationLength];
            short[] destination = original;
            Reader reader = new(writer.WrittenSpan);
            new ArrayFormatter<short>().Deserialize(ref reader, ref destination);

            CollectionAssert.AreEqual(source, destination);
            Assert.AreEqual(destinationLength == source.Count, ReferenceEquals(original, destination));
            Assert.AreEqual(42, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(-1)]
        [TestCase(1)]
        [TestCase(536_870_912)] // Multiplying by sizeof(long) would wrap to zero in 32 bits.
        public void RejectsInvalidPayloadBeforeReplacingDestination(int count)
        {
            long[] original = { 42, 7 };
            long[] destination = original;
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(BitConverter.GetBytes(count));
                new ArrayFormatter<long>().Deserialize(ref reader, ref destination);
            });
            Assert.AreSame(original, destination);
            CollectionAssert.AreEqual(new long[] { 42, 7 }, destination);
        }

        [Test]
        public void RejectsIncompleteCountBeforeAdvancing()
        {
            Reader reader = new(new byte[sizeof(int) - 1]);
            int[] destination = null;
            try
            {
                new ArrayFormatter<int>().Deserialize(ref reader, ref destination);
                Assert.Fail("Expected an incomplete count to be rejected.");
            }
            catch (FastSerializerException)
            {
                Assert.AreEqual(0, reader.Consumed);
                Assert.IsNull(destination);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void RejectsShortOutputBeforeWritingCount(int count)
        {
            byte[] buffer = new byte[sizeof(int) * (count + 1)];
            buffer.AsSpan().Fill(0xFF);
            byte[] expected = (byte[])buffer.Clone();
            expected[0] = 42;
            int[] source = new int[count];
            Writer writer = new(buffer);
            writer.WriteUnmanaged((byte)42);
            try
            {
                new ArrayFormatter<int>().Serialize(ref writer, source);
                Assert.Fail("A partial array must not be written.");
            }
            catch (FastSerializerException)
            {
                Assert.AreEqual(1, writer.WrittenCount);
            }

            CollectionAssert.AreEqual(expected, buffer);
        }
    }
}
