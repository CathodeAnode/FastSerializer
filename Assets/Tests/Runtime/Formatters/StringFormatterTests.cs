using System;
using System.Text;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    [TestFixture(typeof(Utf8StringFormatter))]
    [TestFixture(typeof(Utf16StringFormatter))]
    public class StringFormatterTests<TFormatter>
        where TFormatter : struct, IFormatter<string>
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("hello")]
        [TestCase("Québec 🚀")]
        [TestCase("a\0b")]
        public void Contract(string value)
        {
            string actual = SerializerAssert.RoundTripFramed<TFormatter, string>(value, "original");
            if (value != null && value.Length == 0)
            {
                Assert.AreSame(string.Empty, actual);
            }

            SerializerAssert.AtomicShortWrite<TFormatter, string>(value);
            SerializerAssert.AtomicTruncatedRead<TFormatter, string>(value, "original");
        }

        [TestCase(-2)]
        [TestCase(int.MinValue)]
        [TestCase(int.MaxValue)]
        public void RejectsInvalidLength(int length)
        {
            SerializerAssert.RejectsRead<TFormatter, string>(BitConverter.GetBytes(length), "original");
        }

        [Test]
        public void NullWritesMinusOne()
        {
            CollectionAssert.AreEqual(BitConverter.GetBytes(-1), SerializerAssert.Write<TFormatter, string>(null, sizeof(int)));
        }
    }

    public class StringWireFormatTests
    {
        private const string Sample = "Québec 🚀";

        [Test]
        public void Utf8EncodesByteCountAndPayload()
        {
            byte[] expected = Encoding.UTF8.GetBytes(Sample);
            byte[] actual = SerializerAssert.Write<Utf8StringFormatter, string>(Sample);

            Assert.AreEqual(sizeof(int) + expected.Length, actual.Length);
            Assert.AreEqual(expected.Length, BitConverter.ToInt32(actual, 0));
            CollectionAssert.AreEqual(expected, actual.AsSpan(sizeof(int)).ToArray());
        }

        [Test]
        public void Utf16EncodesCharCountAndPayload()
        {
            byte[] expected = Encoding.Unicode.GetBytes(Sample);
            byte[] actual = SerializerAssert.Write<Utf16StringFormatter, string>(Sample);

            Assert.AreEqual(sizeof(int) + expected.Length, actual.Length);
            Assert.AreEqual(Sample.Length, BitConverter.ToInt32(actual, 0));
            CollectionAssert.AreEqual(expected, actual.AsSpan(sizeof(int)).ToArray());
        }
    }
}
