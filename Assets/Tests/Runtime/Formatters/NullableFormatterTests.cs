using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class NullableFormatterTests
    {
        [Test]
        public void RoundTripsNullableValues()
        {
            TestHelper.ConvertEqual<NullableFormatter<int>, int?>(null);
            TestHelper.ConvertEqual<NullableFormatter<int>, int?>(int.MinValue);
            TestHelper.ConvertEqual<NullableFormatter<double>, double?>(null);
            TestHelper.ConvertEqual<NullableFormatter<double>, double?>(5432.23452345);
            TestHelper.ConvertEqual<NullableFormatter<TestPoint>, TestPoint?>(null);
            TestHelper.ConvertEqual<NullableFormatter<TestPoint>, TestPoint?>(new TestPoint { X = -7, Y = 42 });
        }

        [Test]
        public void NullWritesOnlyFlagAndOverwritesDestination()
        {
            Span<byte> buffer = stackalloc byte[1];
            Writer writer = new(buffer);
            NullableFormatter<int> formatter = default;
            formatter.Serialize(ref writer, null);

            Assert.AreEqual(1, writer.WrittenCount);
            Assert.AreEqual(0, writer.WrittenSpan[0]);

            int? destination = 42;
            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            Assert.IsNull(destination);
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(null)]
        [TestCase(123)]
        public void LeavesNextValueUnread(int? source)
        {
            Span<byte> buffer = stackalloc byte[1 + sizeof(int) + 1];
            Writer writer = new(buffer);
            NullableFormatter<int> formatter = default;
            formatter.Serialize(ref writer, source);
            writer.WriteUnmanaged((byte)42);

            int? destination = -1;
            Reader reader = new(writer.WrittenSpan);
            formatter.Deserialize(ref reader, ref destination);

            Assert.AreEqual(source, destination);
            Assert.AreEqual(42, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void RejectsEmptyInputWithoutModifyingDestination()
        {
            AssertRejected(Array.Empty<byte>());
        }

        [Test]
        public void RejectsTruncatedPayloadWithoutModifyingDestination()
        {
            AssertRejected(new byte[] { 1, 0xAA, 0xBB });
        }

        [Test]
        public void ShortOutputThrows()
        {
            byte[] buffer = new byte[sizeof(int)];
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(buffer);
                new NullableFormatter<int>().Serialize(ref writer, 42);
            });
        }

        private static void AssertRejected(byte[] source)
        {
            int? value = 7;
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(source);
                new NullableFormatter<int>().Deserialize(ref reader, ref value);
            });
            Assert.AreEqual(7, value);
        }
    }
}
