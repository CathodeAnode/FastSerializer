using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    internal struct TestPoint
    {
        public int X;
        public int Y;
    }

    internal static class TestHelper
    {
        public static void ConvertEqual<T>(T value)
            where T : unmanaged
        {
            Writer writer = new(stackalloc byte[64]);
            Serializer.Serialize(ref writer, in value);

            Reader reader = new(writer.WrittenSpan);
            T actual = default;
            Serializer.Deserialize(ref reader, ref actual);

            Assert.AreEqual(value, actual);
            Assert.AreEqual(0, reader.Remaining);
        }

        public static void ConvertEqual<TFormatter, T>(T value)
            where TFormatter : struct, IFormatter<T>
        {
            Span<byte> buffer = stackalloc byte[64];
            TFormatter formatter = default;

            Writer writer = new(buffer);
            formatter.Serialize(ref writer, value);

            Reader reader = new(writer.WrittenSpan);
            T actual = default;
            formatter.Deserialize(ref reader, ref actual);

            Assert.AreEqual(value, actual);
            Assert.AreEqual(0, reader.Remaining);
        }
    }
}
