using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class WriterTests
    {
        [Test]
        public void ReserveBytesReturnsWritableSliceAndAdvancesWriter()
        {
            Writer writer = new(stackalloc byte[4]);
            writer.WriteUnmanaged((byte)1);
            Span<byte> bytes = writer.ReserveBytes(2);
            Assert.AreEqual(2, bytes.Length);
            Assert.AreEqual(3, writer.WrittenCount);
            bytes.Fill(2);
            writer.ReserveBytes(1)[0] = 3;

            Assert.IsTrue(writer.ReserveBytes(0).IsEmpty);
            Assert.AreEqual(0, writer.Remaining);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 2, 3 }, writer.WrittenSpan.ToArray());
        }

        [Test]
        public void NegativeReservationRejectsCountWithoutAdvancing()
        {
            Writer writer = new(stackalloc byte[4]);
            try
            {
                writer.ReserveBytes(-1);
                Assert.Fail("Expected a negative byte count to be rejected.");
            }
            catch (ArgumentOutOfRangeException error)
            {
                Assert.AreEqual("count", error.ParamName);
                Assert.AreEqual(0, writer.WrittenCount);
            }
        }

        [TestCase(4L)]
        [TestCase(4_294_967_297L)]
        public void InsufficientSpaceReportsByteCountsAndLeavesWriterUnchanged(long count)
        {
            byte[] buffer = { 0, 2, 3, 4 };
            Writer writer = new(buffer);
            writer.WriteUnmanaged((byte)1);
            try
            {
                writer.ReserveBytes(count);
                Assert.Fail("Expected the reservation to exceed the remaining space.");
            }
            catch (FastSerializerException error)
            {
                StringAssert.Contains($"{count} bytes", error.Message);
                StringAssert.Contains("3 remain", error.Message);
                Assert.AreEqual(1, writer.WrittenCount);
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

            try
            {
                writer.WriteBytes(new byte[] { 2, 3 });
                Assert.Fail("Expected the write to exceed the remaining space.");
            }
            catch (FastSerializerException)
            {
                Assert.AreEqual(1, writer.WrittenCount);
                Assert.AreEqual(1, writer.Remaining);
                CollectionAssert.AreEqual(new byte[] { 1, 0xBB }, buffer);
            }
        }
    }
}
