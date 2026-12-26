using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class WriterTests
    {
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
