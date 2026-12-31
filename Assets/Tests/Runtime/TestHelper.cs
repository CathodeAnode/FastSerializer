using System;
using NUnit.Framework;
using Unity.Burst;

namespace CathodeAnode.FastSerializer.Tests
{
    internal struct TestPoint
    {
        public int X;
        public int Y;
    }

    internal static class SerializerAssert
    {
        public delegate void ReaderAction(ref FastSerializerReader reader);
        public delegate void WriterAction(ref FastSerializerWriter writer);

        private const byte Leading = 0x5A;
        private const byte Trailing = 0xA5;
        private const byte Fill = 0xCC;

        [BurstDiscard]
        public static void MarkManaged(ref bool compiled) => compiled = false;

        public static byte[] Write<TFormatter, T>(T value, int maxBytes = 1024)
            where TFormatter : struct, IFormatter<T>
        {
            FastSerializerWriter writer = new(new byte[maxBytes]);
            default(TFormatter).Serialize(ref writer, in value);
            return writer.WrittenSpan.ToArray();
        }

        public static T RoundTrip<T>(T value, Action<T, T> equal = null, int maxBytes = 1024)
        {
            FastSerializerWriter writer = new(new byte[maxBytes]);
            FastSerializer.Serialize(ref writer, in value);
            FastSerializerReader reader = new(writer.WrittenSpan);
            T actual = default;
            FastSerializer.Deserialize(ref reader, ref actual);
            AssertEqual(value, actual, equal);
            Assert.AreEqual(0, reader.Remaining);
            return actual;
        }

        public static T RoundTrip<TFormatter, T>(T value, T destination = default, Action<T, T> equal = null, int maxBytes = 1024)
            where TFormatter : struct, IFormatter<T>
        {
            FastSerializerReader reader = new(Write<TFormatter, T>(value, maxBytes));
            default(TFormatter).Deserialize(ref reader, ref destination);
            AssertEqual(value, destination, equal);
            Assert.AreEqual(0, reader.Remaining);
            return destination;
        }

        public static T RoundTripFramed<TFormatter, T>(T value, T destination = default, Action<T, T> equal = null, int maxBytes = 1024)
            where TFormatter : struct, IFormatter<T>
        {
            FastSerializerWriter writer = new(new byte[maxBytes]);
            writer.WriteUnmanaged(Leading);
            default(TFormatter).Serialize(ref writer, in value);
            writer.WriteUnmanaged(Trailing);

            FastSerializerReader reader = new(writer.WrittenSpan);
            Assert.AreEqual(Leading, reader.ReadUnmanaged<byte>());
            default(TFormatter).Deserialize(ref reader, ref destination);
            AssertEqual(value, destination, equal);
            Assert.AreEqual(Trailing, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0, reader.Remaining);
            return destination;
        }

        public static void AtomicShortWrite<TFormatter, T>(T value, int maxBytes = 1024)
            where TFormatter : struct, IFormatter<T>
        {
            int exact = Write<TFormatter, T>(value, maxBytes).Length;
            byte[] buffer = new byte[exact + 1];
            foreach (int size in ShortSizes(exact, 32))
            {
                Span<byte> slice = buffer.AsSpan(0, size + 1);
                slice.Fill(Fill);
                FastSerializerWriter writer = new(slice);
                writer.WriteUnmanaged(Leading);
                Throws<FastSerializerException>(ref writer, (ref FastSerializerWriter w) => default(TFormatter).Serialize(ref w, in value));
                Assert.AreEqual(1, writer.WrittenCount);
                Assert.AreEqual(Leading, slice[0]);
                for (int i = 1; i < slice.Length; i++)
                {
                    Assert.AreEqual(Fill, slice[i]);
                }
            }
        }

        public static void AtomicTruncatedRead<TFormatter, T>(T value, T dirty, Action<T> intact = null, int maxBytes = 1024)
            where TFormatter : struct, IFormatter<T>
        {
            byte[] encoded = Write<TFormatter, T>(value, maxBytes);
            foreach (int length in ShortSizes(encoded.Length, 64))
            {
                RejectsRead<TFormatter, T>(encoded.AsSpan(0, length), dirty, intact);
            }
        }

        public static FastSerializerException RejectsRead<TFormatter, T>(ReadOnlySpan<byte> input, T dirty, Action<T> intact = null)
            where TFormatter : struct, IFormatter<T>
        {
            T original = dirty;
            FastSerializerReader reader = new(input);
            FastSerializerException error = Throws<FastSerializerException>(
                ref reader,
                (ref FastSerializerReader r) => default(TFormatter).Deserialize(ref r, ref dirty));
            if (intact != null)
            {
                intact(dirty);
            }
            else
            {
                Assert.AreEqual(original, dirty);
            }
            return error;
        }

        public static TEx Throws<TEx>(ref FastSerializerReader reader, ReaderAction action)
            where TEx : Exception
        {
            try
            {
                action(ref reader);
            }
            catch (TEx error)
            {
                return error;
            }
            Assert.Fail($"Expected {typeof(TEx).Name}.");
            return null;
        }

        public static TEx Throws<TEx>(ref FastSerializerWriter writer, WriterAction action)
            where TEx : Exception
        {
            try
            {
                action(ref writer);
            }
            catch (TEx error)
            {
                return error;
            }
            Assert.Fail($"Expected {typeof(TEx).Name}.");
            return null;
        }

        public static TEx Throws<TEx>(byte[] buffer, WriterAction action, string expectedParam = null)
            where TEx : Exception
        {
            byte[] snapshot = (byte[])buffer.Clone();
            FastSerializerWriter writer = new(buffer);
            TEx error = Throws<TEx>(ref writer, action);
            CollectionAssert.AreEqual(snapshot, buffer);
            if (expectedParam != null && error is ArgumentException argError)
            {
                Assert.AreEqual(expectedParam, argError.ParamName);
            }
            return error;
        }

        private static void AssertEqual<T>(T expected, T actual, Action<T, T> equal)
        {
            if (equal != null)
            {
                equal(expected, actual);
            }
            else
            {
                Assert.AreEqual(expected, actual);
            }
        }

        private static int[] ShortSizes(int exact, int limit)
        {
            if (exact > limit)
            {
                return new[] { 0, 1, exact / 2, exact - 1 };
            }

            int[] all = new int[exact];
            for (int i = 0; i < exact; i++)
            {
                all[i] = i;
            }
            return all;
        }
    }
}
