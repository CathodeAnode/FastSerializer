using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class ReaderTests
    {
        [Test]
        public void NegativeByteCountRejectsCountWithoutAdvancing()
        {
            FastSerializerReader reader = new(stackalloc byte[4]);
            ArgumentOutOfRangeException error = SerializerAssert.Throws<ArgumentOutOfRangeException>(
                ref reader,
                (ref FastSerializerReader r) => r.ReadBytes(-1));

            Assert.AreEqual("count", error.ParamName);
            Assert.AreEqual(0, reader.Consumed);
        }

        [TestCase(4L)]
        [TestCase(4_294_967_297L)]
        public void TruncatedInputReportsByteCountsWithoutAdvancing(long count)
        {
            FastSerializerReader reader = new(new byte[] { 1, 2, 3, 4 });
            reader.ReadBytes(1);
            FastSerializerException error = SerializerAssert.Throws<FastSerializerException>(
                ref reader,
                (ref FastSerializerReader r) => r.ReadBytes(count));

            StringAssert.Contains($"{count} bytes", error.Message);
            StringAssert.Contains("3 remain", error.Message);
            Assert.AreEqual(1, reader.Consumed);
            Assert.AreEqual(2, reader.ReadUnmanaged<byte>());
        }

        [Test]
        public void ReadBytesReturnsOnlyRequestedSlice()
        {
            byte[] source = { 1, 2, 3, 4 };
            FastSerializerReader reader = new(source);
            reader.ReadBytes(1);
            ReadOnlySpan<byte> bytes = reader.ReadBytes(2);
            source[1] = 42;

            CollectionAssert.AreEqual(new byte[] { 42, 3 }, bytes.ToArray());
            Assert.AreEqual(4, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ReadBytesAndUnmanagedAdvancesPosition()
        {
            const int Value = -100;
            byte[] valueBytes = BitConverter.GetBytes(Value);
            byte[] source = { 42, valueBytes[0], valueBytes[1], valueBytes[2], valueBytes[3], 1, 2 };
            FastSerializerReader reader = new(source);

            Assert.AreEqual((byte)42, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(Value, reader.ReadUnmanaged<int>());
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, reader.ReadBytes(2).ToArray());
            Assert.AreEqual(7, reader.Consumed);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ReadZeroOnEmptyBufferReturnsEmpty()
        {
            FastSerializerReader reader = new(ReadOnlySpan<byte>.Empty);
            Assert.IsTrue(reader.ReadBytes(0).IsEmpty);
            Assert.AreEqual(0, reader.Consumed);
            Assert.AreEqual(0, reader.Remaining);
        }
    }
}
