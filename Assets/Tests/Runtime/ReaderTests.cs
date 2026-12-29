using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class ReaderTests
    {
        [Test]
        public void NegativeByteCountRejectsCountWithoutAdvancing()
        {
            Reader reader = new(stackalloc byte[4]);
            try
            {
                reader.ReadBytes(-1);
                Assert.Fail("Expected a negative byte count to be rejected.");
            }
            catch (ArgumentOutOfRangeException error)
            {
                Assert.AreEqual("count", error.ParamName);
                Assert.AreEqual(0, reader.Consumed);
            }
        }

        [TestCase(4L)]
        [TestCase(4_294_967_297L)]
        public void TruncatedInputReportsByteCountsWithoutAdvancing(long count)
        {
            Reader reader = new(new byte[] { 1, 2, 3, 4 });
            reader.ReadBytes(1);
            try
            {
                reader.ReadBytes(count);
                Assert.Fail("Expected the read to exceed the remaining bytes.");
            }
            catch (FastSerializerException error)
            {
                StringAssert.Contains($"{count} bytes", error.Message);
                StringAssert.Contains("3 remain", error.Message);
                Assert.AreEqual(1, reader.Consumed);
                Assert.AreEqual(2, reader.ReadUnmanaged<byte>());
            }
        }

        [Test]
        public void ReadBytesReturnsOnlyRequestedSlice()
        {
            byte[] source = { 1, 2, 3, 4 };
            Reader reader = new(source);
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
    }
}
