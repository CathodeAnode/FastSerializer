using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class SerializerTests
    {
        [Test]
        public void InstanceMatchesStaticLayoutAndReusesGeneratedDestination()
        {
            GeneratedMessage source = new()
            {
                Text = new string('é', 4096),
                Point = new GeneratedPoint { X = 42, Y = -1 },
                Scores = new List<int> { 1, 2, 3 },
                Values = new Dictionary<int, int> { [4] = 5 },
                Optional = 6
            };
            FastSerializerWriter writer = new(new byte[16384]);
            FastSerializer.Serialize(ref writer, source);

            using FastSerializer serializer = new(16);
            serializer.Serialize(source);
            ReadOnlySpan<byte> bytes = serializer.WrittenSpan;
            Assert.IsTrue(bytes.SequenceEqual(writer.WrittenSpan));
            GeneratedMessage destination = serializer.Deserialize<GeneratedMessage>();
            Assert.AreEqual(source.Text, destination.Text);
            Assert.AreEqual(42, destination.Point.X);
            Assert.AreEqual(5, destination.Values[4]);
            Assert.AreEqual(6, destination.Optional);

            List<int> scores = destination.Scores;
            scores.Clear();
            serializer.Deserialize(ref destination);
            Assert.AreSame(scores, destination.Scores);
            CollectionAssert.AreEqual(source.Scores, scores);

            GeneratedMessage fromBytes = FastSerializer.Deserialize<GeneratedMessage>(bytes);
            Assert.AreEqual(source.Text, fromBytes.Text);
            scores.Clear();
            FastSerializer.Deserialize(bytes, ref destination);
            Assert.AreSame(scores, destination.Scores);
            CollectionAssert.AreEqual(source.Scores, scores);
        }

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
