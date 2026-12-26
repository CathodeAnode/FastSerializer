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
            byte[] bytes = Serializer.Serialize(value);
            Assert.AreEqual(value, Serializer.Deserialize<T>(bytes));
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
