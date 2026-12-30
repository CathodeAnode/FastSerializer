using System;
using System.Text;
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
            TestHelper.ConvertEqual<Utf8StringFormatter, string>(value);
            TestHelper.ConvertEqual<Utf16StringFormatter, string>(value);
        }

        [Test]
        public void Utf8StringFormatterEncodesUtf8ByteCountAndPayload()
        {
            const string Source = "Québec 🚀";
            byte[] expected = Encoding.UTF8.GetBytes(Source);

            Span<byte> buffer = stackalloc byte[sizeof(int) + expected.Length];
            Writer writer = new(buffer);
            new Utf8StringFormatter().Serialize(ref writer, Source);

            Assert.AreEqual(sizeof(int) + expected.Length, writer.WrittenCount);
            Assert.AreEqual(expected.Length, BitConverter.ToInt32(writer.WrittenSpan));
            CollectionAssert.AreEqual(expected, writer.WrittenSpan.Slice(sizeof(int)).ToArray());
        }

        [Test]
        public void Utf16StringFormatterEncodesCharLengthAndPayload()
        {
            const string Source = "Québec 🚀";
            int expectedBytes = Source.Length * sizeof(char);

            Span<byte> buffer = stackalloc byte[sizeof(int) + expectedBytes];
            Writer writer = new(buffer);
            new Utf16StringFormatter().Serialize(ref writer, Source);

            Assert.AreEqual(sizeof(int) + expectedBytes, writer.WrittenCount);
            Assert.AreEqual(Source.Length, BitConverter.ToInt32(writer.WrittenSpan));
        }

        [Test]
        public void NullStringWritesMinusOneAndOverwritesDestination()
        {
            Span<byte> buffer = stackalloc byte[sizeof(int)];
            Writer writer = new(buffer);
            Utf8StringFormatter formatter = default;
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
            Utf8StringFormatter formatter = default;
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
            Span<byte> buffer = stackalloc byte[sizeof(int) + Encoding.UTF8.GetByteCount(Source) + 1];
            Writer writer = new(buffer);
            Utf8StringFormatter formatter = default;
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
            byte[] buffer = { 1, 2, 3, 4, 5, 6 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new Utf8StringFormatter().Serialize(ref writer, "abc");
            });
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5, 6 }, buffer);
        }

        private static void AssertRejected(byte[] source)
        {
            string value = "original";
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(source);
                new Utf8StringFormatter().Deserialize(ref reader, ref value);
            });
            Assert.AreEqual("original", value);
        }
    }
}
