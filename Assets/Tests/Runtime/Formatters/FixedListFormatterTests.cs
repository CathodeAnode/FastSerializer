using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class FixedListFormatterTests
    {
        [Test]
        public void ResolvesAllFixedCapacities()
        {
            AssertFixed<FixedString32Bytes, byte>();
            AssertFixed<FixedString64Bytes, byte>();
            AssertFixed<FixedString128Bytes, byte>();
            AssertFixed<FixedString512Bytes, byte>();
            AssertFixed<FixedString4096Bytes, byte>();
            AssertFixed<FixedList32Bytes<int>, int>();
            AssertFixed<FixedList64Bytes<int>, int>();
            AssertFixed<FixedList128Bytes<int>, int>();
            AssertFixed<FixedList512Bytes<int>, int>();
            AssertFixed<FixedList4096Bytes<int>, int>();
        }

        [TestCase("")]
        [TestCase("Québec 🚀")]
        [TestCase("12345678901234567890")]
        [TestCase("123456789012345678901234567é")]
        public void Contract(string text)
        {
            FixedString32Bytes value = new(text);
            FixedString32Bytes dirty = new("original");
            SerializerAssert.RoundTripFramed<FixedListFormatter<FixedString32Bytes, byte>, FixedString32Bytes>(value, dirty);
            SerializerAssert.AtomicShortWrite<FixedListFormatter<FixedString32Bytes, byte>, FixedString32Bytes>(value);
            SerializerAssert.AtomicTruncatedRead<FixedListFormatter<FixedString32Bytes, byte>, FixedString32Bytes>(value, dirty);
        }

        [TestCase(-1)]
        [TestCase(30)]
        public void InvalidLengthReportsLengthAndCapacity(int length)
        {
            byte[] source = new byte[sizeof(int) + Math.Max(0, length)];
            BitConverter.GetBytes(length).CopyTo(source, 0);
            FastSerializerException error = Rejects(source);
            StringAssert.Contains(length.ToString(), error.Message);
            StringAssert.Contains(FixedString32Bytes.UTF8MaxLengthInBytes.ToString(), error.Message);
        }

        [Test]
        public void TruncatedPayloadReportsRequiredAndRemainingBytes()
        {
            byte[] source = new byte[sizeof(int) + 2];
            BitConverter.GetBytes(5).CopyTo(source, 0);
            FastSerializerException error = Rejects(source);
            StringAssert.Contains("5 bytes", error.Message);
            StringAssert.Contains("2 remain", error.Message);
        }

        private static void AssertFixed<TList, T>()
            where TList : unmanaged, INativeList<T>
            where T : unmanaged
        {
            Assert.IsInstanceOf<FixedListFormatter<TList, T>>(FormatterProvider.Get<TList>());
            SerializerAssert.RoundTrip(default(TList));
        }

        private static FastSerializerException Rejects(byte[] source)
        {
            return SerializerAssert.RejectsRead<FixedListFormatter<FixedString32Bytes, byte>, FixedString32Bytes>(
                source,
                new FixedString32Bytes("original"),
                actual => Assert.AreEqual("original", actual.ToString()));
        }
    }
}
