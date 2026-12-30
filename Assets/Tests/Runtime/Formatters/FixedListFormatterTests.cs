using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class FixedListFormatterTests
    {
        [TestCase("")]
        [TestCase("Québec 🚀")]
        [TestCase("12345678901234567890")]
        [TestCase("123456789012345678901234567é")]
        public void RoundTripsUtf8(string text)
        {
            TestHelper.ConvertEqual<FixedListFormatter<FixedString32Bytes, byte>, FixedString32Bytes>(new FixedString32Bytes(text));
        }

        [TestCase(-1)]
        [TestCase(30)]
        public void InvalidLengthReportsLengthAndCapacity(int length)
        {
            byte[] source = new byte[sizeof(int) + Math.Max(0, length)];
            BitConverter.GetBytes(length).CopyTo(source, 0);
            FastSerializerException error = AssertRejected(source);
            StringAssert.Contains(length.ToString(), error.Message);
            StringAssert.Contains(FixedString32Bytes.UTF8MaxLengthInBytes.ToString(), error.Message);
        }

        [Test]
        public void TruncatedLengthLeavesDestinationUnchanged()
        {
            FixedString32Bytes value = new("original");
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(new byte[sizeof(int) - 1]);
                new FixedListFormatter<FixedString32Bytes, byte>().Deserialize(ref reader, ref value);
            });
            Assert.AreEqual("original", value.ToString());
        }

        [Test]
        public void TruncatedPayloadReportsRequiredAndRemainingBytes()
        {
            byte[] source = new byte[sizeof(int) + 2];
            BitConverter.GetBytes(5).CopyTo(source, 0);
            FastSerializerException error = AssertRejected(source);
            StringAssert.Contains("5 bytes", error.Message);
            StringAssert.Contains("2 remain", error.Message);
        }

        [Test]
        public void TruncatedPayloadDoesNotGrowDestination()
        {
            AssertRejected(BitConverter.GetBytes(FixedString32Bytes.UTF8MaxLengthInBytes));
        }

        [Test]
        public void ShortOutputLeavesBufferUnchanged()
        {
            FixedString32Bytes value = new("é");
            byte[] buffer = { 1, 2, 3, 4, 5 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new FixedListFormatter<FixedString32Bytes, byte>().Serialize(ref writer, value);
            });
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, buffer);
        }

        private static FastSerializerException AssertRejected(byte[] source)
        {
            FixedString32Bytes value = new("original");
            FastSerializerException error = Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(source);
                new FixedListFormatter<FixedString32Bytes, byte>().Deserialize(ref reader, ref value);
            });
            Assert.AreEqual("original", value.ToString());
            return error;
        }
    }
}
