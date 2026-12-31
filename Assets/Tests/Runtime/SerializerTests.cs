using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class SerializerTests
    {
        [Test]
        public void RoundTripsUnmanagedValues()
        {
            SerializerAssert.RoundTrip((byte)42);
            SerializerAssert.RoundTrip(int.MinValue);
            SerializerAssert.RoundTrip(0x12345678);
            SerializerAssert.RoundTrip(23452345.65436);
            SerializerAssert.RoundTrip(new TestPoint { X = -7, Y = 42 });
        }

        [Test]
        public void UsesGeneratedFormatterAtCurrentPosition()
        {
            GeneratedPoint source = new() { X = 1, Y = 2, Excluded = 3 };
            GeneratedPoint destination = SerializerAssert.RoundTripFramed<GeneratedPoint.Formatter, GeneratedPoint>(
                source,
                new GeneratedPoint { Excluded = 99 },
                (expected, actual) =>
                {
                    Assert.AreEqual(expected.X, actual.X);
                    Assert.AreEqual(expected.Y, actual.Y);
                    Assert.AreEqual(99, actual.Excluded);
                });
            Assert.AreEqual(99, destination.Excluded);
        }

        [Test]
        public void ShortBuffersThrowWithoutMutating()
        {
            byte[] dest = { 1, 2, 3 };
            SerializerAssert.Throws<FastSerializerException>(dest, (ref FastSerializerWriter w) => FastSerializer.Serialize(ref w, 42));

            int value = 123;
            FastSerializerReader reader = new(dest);
            SerializerAssert.Throws<FastSerializerException>(ref reader, (ref FastSerializerReader r) => FastSerializer.Deserialize(ref r, ref value));
            Assert.AreEqual(123, value);
        }
    }
}
