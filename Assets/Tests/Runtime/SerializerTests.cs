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
        public void UsesGeneratedFormatterAtCurrentPosition()
        {
            GeneratedPoint source = new() { X = 1, Y = 2, Excluded = 3 };
            Writer writer = new(stackalloc byte[2 + 2 * sizeof(int)]);
            writer.WriteUnmanaged((byte)42);
            Serializer.Serialize(ref writer, in source);
            writer.WriteUnmanaged((byte)7);

            Reader reader = new(writer.WrittenSpan);
            Assert.AreEqual(42, reader.ReadUnmanaged<byte>());
            GeneratedPoint destination = new() { Excluded = 99 };
            Serializer.Deserialize(ref reader, ref destination);

            Assert.AreEqual(source.X, destination.X);
            Assert.AreEqual(source.Y, destination.Y);
            Assert.AreEqual(99, destination.Excluded);
            Assert.AreEqual(7, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ShortBuffersThrowWithoutMutating()
        {
            byte[] dest = new byte[] { 1, 2, 3 };
            Assert.Throws<FastSerializerException>(() =>
            {
                Writer writer = new(dest);
                Serializer.Serialize(ref writer, 42);
            });
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, dest);

            int value = 123;
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader reader = new(dest);
                Serializer.Deserialize(ref reader, ref value);
            });
            Assert.AreEqual(123, value);
        }
    }
}
