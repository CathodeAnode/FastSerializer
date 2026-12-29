using System;
using System.Runtime.InteropServices;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class WriterTests
    {
        [Test]
        public void LengthPrefixedSpanRejectsOverflowBeforeWritingThePrefix()
        {
            long first = 42;
            ReadOnlySpan<long> source = MemoryMarshal.CreateReadOnlySpan(ref first, 536_870_913);
            byte[] buffer = new byte[sizeof(int) + sizeof(long)];
            Writer writer = new(buffer);
            try
            {
                writer.WriteLengthPrefixedSpan(source);
                Assert.Fail("The byte count must not wrap to eight.");
            }
            catch (ArgumentException)
            {
                Assert.AreEqual(0, writer.WrittenCount);
                CollectionAssert.AreEqual(new byte[buffer.Length], buffer);
            }
        }

        [Test]
        public void UnmanagedSpanWritesOnlyElementsAtCurrentOffset()
        {
            ReadOnlySpan<int> values = stackalloc int[] { 42, -7 };
            Span<byte> buffer = stackalloc byte[1 + 2 * sizeof(int)];
            Writer writer = new(buffer);
            writer.WriteUnmanaged((byte)1);
            writer.WriteUnmanagedSpan(values);
            writer.WriteUnmanagedSpan(ReadOnlySpan<int>.Empty);

            Assert.AreEqual(buffer.Length, writer.WrittenCount);
            Assert.AreEqual(1, buffer[0]);
            Assert.AreEqual(42, BitConverter.ToInt32(buffer.Slice(1)));
            Assert.AreEqual(-7, BitConverter.ToInt32(buffer.Slice(1 + sizeof(int))));
        }

        [Test]
        public void UnmanagedSpanRejectsByteCountThatWouldWrapToEight()
        {
            // Only the length is under test. Even a wrapped copy would touch just the first long.
            long value = 42;
            ReadOnlySpan<long> source = MemoryMarshal.CreateReadOnlySpan(ref value, 536_870_913);
            byte[] buffer = new byte[sizeof(long)];
            Writer writer = new(buffer);
            try
            {
                writer.WriteUnmanagedSpan(source);
                Assert.Fail("The byte count must not wrap to eight.");
            }
            catch (ArgumentException)
            {
                Assert.AreEqual(0, writer.WrittenCount);
                CollectionAssert.AreEqual(new byte[sizeof(long)], buffer);
            }
        }

        [Test]
        public void UnmanagedSpanRejectsShortBufferWithoutWriting()
        {
            byte[] buffer = { 1, 2, 3, 4 };
            Writer writer = new(buffer);
            try
            {
                writer.WriteUnmanagedSpan<int>(new[] { 42, -7 });
                Assert.Fail("Expected the writer to reject a partial span.");
            }
            catch (ArgumentException)
            {
                Assert.AreEqual(0, writer.WrittenCount);
                CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, buffer);
            }
        }

        [Test]
        public void WriteBytesAndUnmanagedAdvancesPosition()
        {
            const int Value = -100;
            Span<byte> buffer = stackalloc byte[8];
            Writer writer = new(buffer);

            writer.WriteUnmanaged((byte)42);
            writer.WriteUnmanaged(Value);
            writer.WriteBytes(new byte[] { 1, 2 });

            Assert.AreEqual(7, writer.WrittenCount);
            Assert.AreEqual(1, writer.Remaining);
            Assert.AreEqual(42, writer.WrittenSpan[0]);
            CollectionAssert.AreEqual(BitConverter.GetBytes(Value), writer.WrittenSpan.Slice(1, sizeof(int)).ToArray());
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, writer.WrittenSpan.Slice(5, 2).ToArray());
        }

        [Test]
        public void WriteEmptyOnEmptyBufferSucceeds()
        {
            Writer writer = new(Span<byte>.Empty);
            writer.WriteBytes(ReadOnlySpan<byte>.Empty);

            Assert.AreEqual(0, writer.WrittenCount);
            Assert.AreEqual(0, writer.Remaining);
            Assert.IsTrue(writer.WrittenSpan.IsEmpty);
        }

        [Test]
        public void WritePastCapacityThrowsWithoutAdvancing()
        {
            byte[] buffer = new byte[] { 0xAA, 0xBB };
            Writer writer = new(buffer);
            writer.WriteBytes(new byte[] { 1 });

            bool threw = false;
            try
            {
                writer.WriteBytes(new byte[] { 2, 3 });
            }
            catch (ArgumentException)
            {
                threw = true;
            }

            Assert.IsTrue(threw);
            Assert.AreEqual(1, writer.WrittenCount);
            Assert.AreEqual(1, writer.Remaining);
            CollectionAssert.AreEqual(new byte[] { 1, 0xBB }, buffer);
        }
    }
}
