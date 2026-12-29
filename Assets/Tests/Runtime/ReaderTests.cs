using System;
using System.Runtime.InteropServices;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class ReaderTests
    {
        [Test]
        public void BlockAtOddOffsetCannotConsumeTheNextValue()
        {
            Writer writer = new(stackalloc byte[16]);
            writer.WriteUnmanaged((byte)1);
            writer.WriteLengthPrefixedSpan<int>(new[] { 42, -7 });
            writer.WriteUnmanaged((byte)9);

            Reader reader = new(writer.WrittenSpan);
            Assert.AreEqual(1, reader.ReadUnmanaged<byte>());
            int count = reader.ReadUnmanaged<int>();
            Assert.AreEqual(2, count);
            Reader block = reader.ReadUnmanagedBlock<int>(count);
            Assert.AreEqual(1, reader.Remaining);
            Assert.AreEqual(42, block.ReadUnmanaged<int>());
            Assert.AreEqual(-7, block.ReadUnmanaged<int>());
            Assert.AreEqual(0, block.Remaining);
            Assert.AreEqual(9, reader.ReadUnmanaged<byte>());
        }

        [TestCase(-1)]
        [TestCase(2)]
        [TestCase(536_870_913)]
        public void InvalidBlockDoesNotAdvanceReader(int count)
        {
            Reader reader = new(new byte[sizeof(long)]);
            try
            {
                reader.ReadUnmanagedBlock<long>(count);
                Assert.Fail("Expected a negative, truncated or oversized block to be rejected.");
            }
            catch (FastSerializerException)
            {
                Assert.AreEqual(0, reader.Consumed);
            }
        }

        [Test]
        public void UnmanagedSpanFillsOnlyTheDestinationSlice()
        {
            Span<byte> buffer = stackalloc byte[2 + 2 * sizeof(int)];
            Writer writer = new(buffer);
            writer.WriteUnmanaged((byte)1);
            writer.WriteUnmanaged(42);
            writer.WriteUnmanaged(-7);
            writer.WriteUnmanaged((byte)9);

            Span<int> values = stackalloc int[] { 10, 11, 12, 13 };
            Reader reader = new(writer.WrittenSpan);
            reader.ReadBytes(1);
            reader.ReadUnmanagedSpan(Span<int>.Empty);
            reader.ReadUnmanagedSpan(values.Slice(1, 2));

            CollectionAssert.AreEqual(new[] { 10, 42, -7, 13 }, values.ToArray());
            Assert.AreEqual(1 + 2 * sizeof(int), reader.Consumed);
            Assert.AreEqual(9, reader.ReadUnmanaged<byte>());
        }

        [Test]
        public void UnmanagedSpanRejectsByteCountThatWouldWrapToEight()
        {
            // Only the length is under test. Even a wrapped copy would touch just the first long.
            long value = 42;
            Span<long> destination = MemoryMarshal.CreateSpan(ref value, 536_870_913);
            Reader reader = new(new byte[sizeof(long)]);
            try
            {
                reader.ReadUnmanagedSpan(destination);
                Assert.Fail("The byte count must not wrap to eight.");
            }
            catch (ArgumentOutOfRangeException)
            {
                Assert.AreEqual(0, reader.Consumed);
                Assert.AreEqual(42, value);
            }
        }

        [Test]
        public void UnmanagedSpanRejectsShortInputWithoutReading()
        {
            Reader reader = new(new byte[sizeof(int)]);
            int[] destination = { 1, 2 };
            try
            {
                reader.ReadUnmanagedSpan(destination.AsSpan());
                Assert.Fail("Expected the reader to reject a partial span.");
            }
            catch (ArgumentOutOfRangeException)
            {
                Assert.AreEqual(0, reader.Consumed);
                CollectionAssert.AreEqual(new[] { 1, 2 }, destination);
            }
        }

        [Test]
        public void ReadBytesAndUnmanagedAdvancesPosition()
        {
            const int Value = -100;
            byte[] valueBytes = BitConverter.GetBytes(Value);
            byte[] source = new byte[] { 42, valueBytes[0], valueBytes[1], valueBytes[2], valueBytes[3], 1, 2 };

            Reader reader = new(source);

            Assert.AreEqual((byte)42, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(Value, reader.ReadUnmanaged<int>());
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, reader.ReadBytes(2).ToArray());
            Assert.AreEqual(7, reader.Consumed);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ReadZeroOnEmptyBufferReturnsEmpty()
        {
            Reader reader = new(ReadOnlySpan<byte>.Empty);

            Assert.IsTrue(reader.ReadBytes(0).IsEmpty);
            Assert.AreEqual(0, reader.Consumed);
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void ReadInvalidCountThrowsWithoutAdvancing(int count)
        {
            Reader reader = new(new byte[] { 1, 2, 3 });
            _ = reader.ReadBytes(1);

            bool threw = false;
            try
            {
                _ = reader.ReadBytes(count);
            }
            catch (ArgumentOutOfRangeException)
            {
                threw = true;
            }

            Assert.IsTrue(threw);
            Assert.AreEqual(1, reader.Consumed);
            Assert.AreEqual(2, reader.Remaining);
        }
    }
}
