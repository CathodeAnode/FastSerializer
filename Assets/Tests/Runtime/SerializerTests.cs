using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class SerializerTests
    {
        [Test]
        public void RoundTripsUnmanagedValues()
        {
            TestHelper.ConvertEqual((byte)42);
            TestHelper.ConvertEqual(int.MinValue);
            TestHelper.ConvertEqual(0x12345678);
            TestHelper.ConvertEqual(23452345.65436);
            TestHelper.ConvertEqual(new TestPoint { X = -7, Y = 42 });
        }

        [Test]
        public void SpanOverloadsWriteAndReadSingleValue()
        {
            const int Value = 0x12345678;
            Span<byte> buffer = stackalloc byte[6];
            buffer.Fill(0xFF);

            int written = Serializer.Serialize(buffer.Slice(1), Value);
            Assert.AreEqual(sizeof(int), written);
            Assert.AreEqual(0xFF, buffer[0]);
            Assert.AreEqual(0xFF, buffer[5]);

            int actual = 0;
            int consumed = Serializer.Deserialize(buffer.Slice(1), ref actual);
            Assert.AreEqual(written, consumed);
            Assert.AreEqual(Value, actual);
        }

        [Test]
        public void ShortBuffersThrowWithoutMutating()
        {
            byte[] dest = new byte[] { 1, 2, 3 };
            Assert.Throws<ArgumentException>(() => Serializer.Serialize(dest, 42));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, dest);

            int value = 123;
            Assert.Throws<ArgumentOutOfRangeException>(() => Serializer.Deserialize(new byte[3], ref value));
            Assert.AreEqual(123, value);
        }
    }
}
