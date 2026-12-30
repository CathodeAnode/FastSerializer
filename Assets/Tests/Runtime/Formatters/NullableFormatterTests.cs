using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class NullableFormatterTests
    {
        [Test]
        public void RoundTripsNullableValues()
        {
            SerializerAssert.RoundTrip<NullableFormatter<int>, int?>(int.MinValue);
            SerializerAssert.RoundTrip<NullableFormatter<double>, double?>(null, 1.0);
            SerializerAssert.RoundTrip<NullableFormatter<double>, double?>(5432.23452345);
            SerializerAssert.RoundTrip<NullableFormatter<TestPoint>, TestPoint?>(null, new TestPoint { X = 1 });
            SerializerAssert.RoundTrip<NullableFormatter<TestPoint>, TestPoint?>(new TestPoint { X = -7, Y = 42 });
        }

        [TestCase(null)]
        [TestCase(123)]
        public void Contract(int? source)
        {
            SerializerAssert.RoundTripFramed<NullableFormatter<int>, int?>(source, -1);
            SerializerAssert.AtomicShortWrite<NullableFormatter<int>, int?>(source);
            SerializerAssert.AtomicTruncatedRead<NullableFormatter<int>, int?>(source, 7);
        }

        [Test]
        public void NullWritesOnlyZeroFlag()
        {
            CollectionAssert.AreEqual(new byte[] { 0 }, SerializerAssert.Write<NullableFormatter<int>, int?>(null, 1));
        }
    }
}
