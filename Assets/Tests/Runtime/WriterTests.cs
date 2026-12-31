using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class WriterTests
    {
        [Test]
        public void ReserveBytesReturnsWritableSliceAndAdvancesWriter()
        {
            FastSerializerWriter writer = new(stackalloc byte[4]);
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
            FastSerializerWriter writer = new(stackalloc byte[4]);
            ArgumentOutOfRangeException error = SerializerAssert.Throws<ArgumentOutOfRangeException>(
                ref writer,
                (ref FastSerializerWriter w) => w.ReserveBytes(-1));

            Assert.AreEqual("count", error.ParamName);
            Assert.AreEqual(0, writer.WrittenCount);
        }

        [TestCase(4L)]
        [TestCase(4_294_967_297L)]
        public void InsufficientSpaceReportsByteCountsAndLeavesWriterUnchanged(long count)
        {
            byte[] buffer = { 0, 2, 3, 4 };
            FastSerializerWriter writer = new(buffer);
            writer.WriteUnmanaged((byte)1);
            FastSerializerException error = SerializerAssert.Throws<FastSerializerException>(
                ref writer,
                (ref FastSerializerWriter w) => w.ReserveBytes(count));

            StringAssert.Contains($"{count} bytes", error.Message);
            StringAssert.Contains("3 remain", error.Message);
            Assert.AreEqual(1, writer.WrittenCount);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, buffer);
        }

        [Test]
        public void WriteBytesAndUnmanagedAdvancesPosition()
        {
            const int Value = -100;
            FastSerializerWriter writer = new(stackalloc byte[8]);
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
            FastSerializerWriter writer = new(Span<byte>.Empty);
            writer.WriteBytes(ReadOnlySpan<byte>.Empty);
            Assert.AreEqual(0, writer.WrittenCount);
            Assert.AreEqual(0, writer.Remaining);
            Assert.IsTrue(writer.WrittenSpan.IsEmpty);
        }

        [Test]
        public void WritePastCapacityThrowsWithoutAdvancing()
        {
            byte[] buffer = { 0xAA, 0xBB };
            FastSerializerWriter writer = new(buffer);
            writer.WriteBytes(new byte[] { 1 });

            SerializerAssert.Throws<FastSerializerException>(
                ref writer,
                (ref FastSerializerWriter w) => w.WriteBytes(new byte[] { 2, 3 }));

            Assert.AreEqual(1, writer.WrittenCount);
            Assert.AreEqual(1, writer.Remaining);
            CollectionAssert.AreEqual(new byte[] { 1, 0xBB }, buffer);
        }
    }
}
