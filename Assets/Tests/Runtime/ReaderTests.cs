using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class ReaderTests
    {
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
