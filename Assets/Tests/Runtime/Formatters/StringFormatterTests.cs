using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class StringFormatterTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("hello")]
        [TestCase("Québec 🚀")]
        [TestCase("a\0b")]
        public void RoundTripsStrings(string value)
        {
            TestHelper.ConvertEqual<StringFormatter, string>(value);
        }

        [Test]
        public void NullStringWritesMinusOneAndOverwritesDestination()
        {
            Span<byte> buffer = stackalloc byte[sizeof(int)];
            Writer writer = new(buffer);
            StringFormatter formatter = default;
            formatter.Serialize(ref writer, null);

            Assert.AreEqual(sizeof(int), writer.WrittenCount);
            Assert.AreEqual(-1, BitConverter.ToInt32(writer.WrittenSpan));

            string destination = "original";
            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            Assert.IsNull(destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void EmptyStringReturnsStringEmptyAndOverwritesDestination()
        {
            Span<byte> buffer = stackalloc byte[sizeof(int)];
            Writer writer = new(buffer);
            StringFormatter formatter = default;
            formatter.Serialize(ref writer, string.Empty);

            Assert.AreEqual(sizeof(int), writer.WrittenCount);
            Assert.AreEqual(0, BitConverter.ToInt32(writer.WrittenSpan));

            string destination = "original";
            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            Assert.AreSame(string.Empty, destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void LeavesNextValueUnread()
        {
            const string Source = "test";
            Span<byte> buffer = stackalloc byte[sizeof(int) + Source.Length * sizeof(char) + 1];
            Writer writer = new(buffer);
            StringFormatter formatter = default;
            formatter.Serialize(ref writer, Source);
            writer.WriteUnmanaged((byte)42);

            string destination = null;
            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            Assert.AreEqual(Source, destination);
            Assert.AreEqual(42, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(-2)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidLength(int length)
        {
            AssertRejected(BitConverter.GetBytes(length));
        }

        [Test]
        public void RejectsTruncatedHeader()
        {
            AssertRejected(new byte[3]);
        }

        [Test]
        public void RejectsTruncatedPayload()
        {
            byte[] source = new byte[sizeof(int) + 4];
            BitConverter.GetBytes(5).CopyTo(source, 0);
            AssertRejected(source);
        }

        [Test]
        public void ShortOutputLeavesBufferUnchanged()
        {
            byte[] buffer = { 1, 2, 3, 4, 5, 6, 7 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new StringFormatter().Serialize(ref writer, "abc");
            });
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5, 6, 7 }, buffer);
        }

        private static void AssertRejected(byte[] source)
        {
            string value = "original";
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(source);
                new StringFormatter().Deserialize(ref reader, ref value);
            });
            Assert.AreEqual("original", value);
        }
    }
}
