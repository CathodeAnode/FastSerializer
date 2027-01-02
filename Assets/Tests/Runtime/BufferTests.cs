using System;
using NUnit.Framework;

namespace CathodeAnode.FastSerializer.Tests
{
    public class BufferTests
    {
        // A formatter that lets each test exercise a specific sequence of writer operations.
        private readonly struct WriteFormatter : IFormatter<SerializerAssert.WriterAction>
        {
            public void Serialize(ref FastSerializerWriter writer, in SerializerAssert.WriterAction value) => value(ref writer);
            public void Deserialize(ref FastSerializerReader reader, ref SerializerAssert.WriterAction value) => throw new NotSupportedException();
        }

        [OneTimeSetUp]
        public void RegisterFormatter() => FormatterProvider.Register(new WriteFormatter());

        [Test]
        public void AllocatesOnFirstWriteAndRetainsCapacityAcrossValues()
        {
            using FastSerializer serializer = new(512);
            Assert.AreEqual(42, FastSerializer.Deserialize<int>(BitConverter.GetBytes(42)));
            Assert.AreEqual(0, serializer.Capacity);
            Assert.IsTrue(serializer.WrittenSpan.IsEmpty);

            serializer.Serialize(42);
            Assert.AreEqual(42, serializer.Deserialize<int>());
            int reused = 0;
            serializer.Deserialize(ref reused);
            Assert.AreEqual(42, reused);
            int capacity = serializer.Capacity;
            Assert.GreaterOrEqual(capacity, 512);
            serializer.Clear();
            Assert.AreEqual(0, serializer.WrittenCount);
            Assert.AreEqual(capacity, serializer.Capacity);

            serializer.Serialize(new byte[capacity - sizeof(int)]);
            Assert.AreEqual(capacity, serializer.WrittenCount);
            Assert.AreEqual(capacity, serializer.Capacity);
            serializer.Serialize((byte)7);
            Assert.AreEqual(capacity, serializer.Capacity);
            CollectionAssert.AreEqual(new byte[] { 7 }, serializer.WrittenSpan.ToArray());
        }

        [Test]
        public void GrowthPreservesPreviousWritesAndInvokesFormatterOnce()
        {
            using FastSerializer serializer = new(1);
            int calls = 0;
            int firstCapacity = 0;
            SerializerAssert.WriterAction write = (ref FastSerializerWriter writer) =>
            {
                calls++;
                writer.WriteUnmanaged((byte)1);
                writer.ReserveBytes(writer.Remaining).Fill(2);
                firstCapacity = writer.WrittenCount;
                writer.WriteUnmanaged((byte)3);
                writer.WriteBytes(new byte[1024]);
                writer.ReserveBytes(8192L).Fill(4);
            };

            serializer.Serialize(write);
            ReadOnlySpan<byte> bytes = serializer.WrittenSpan;
            Assert.AreEqual(1, calls);
            Assert.AreEqual(firstCapacity + 1 + 1024 + 8192, bytes.Length);
            Assert.AreEqual(1, bytes[0]);
            Assert.AreEqual(2, bytes[firstCapacity - 1]);
            Assert.AreEqual(3, bytes[firstCapacity]);
            Assert.AreEqual(0, bytes[firstCapacity + 1024]);
            Assert.AreEqual(4, bytes[bytes.Length - 1]);
        }

        [Test]
        public void CanAppendFromThePooledBufferWhileGrowing()
        {
            using FastSerializer serializer = new(16);
            int firstLength = 0;
            SerializerAssert.WriterAction write = (ref FastSerializerWriter writer) =>
            {
                writer.WriteUnmanaged((byte)42);
                writer.ReserveBytes(writer.Remaining).Fill(7);
                firstLength = writer.WrittenCount;
                writer.WriteBytes(writer.WrittenSpan);
                writer.ReserveBytes(writer.Remaining).Clear();
                writer.WriteUnmanaged(in writer.WrittenSpan[0]);
            };

            serializer.Serialize(write);
            ReadOnlySpan<byte> bytes = serializer.WrittenSpan;
            Assert.IsTrue(bytes.Slice(0, firstLength).SequenceEqual(bytes.Slice(firstLength, firstLength)));
            Assert.AreEqual(42, bytes[bytes.Length - 1]);
        }

        [Test]
        public void FormatterCannotInvalidateTheBufferDuringAWrite()
        {
            using FastSerializer serializer = new();
            SerializerAssert.WriterAction write = (ref FastSerializerWriter writer) =>
            {
                Span<byte> bytes = writer.ReserveBytes(1);
                Assert.Throws<InvalidOperationException>(() => serializer.Serialize(123));
                Assert.Throws<InvalidOperationException>(() => serializer.Clear());
                Assert.Throws<InvalidOperationException>(() => serializer.Dispose());
                bytes[0] = 42;
            };

            serializer.Serialize(write);
            Assert.AreEqual(42, serializer.WrittenSpan[0]);
        }

        [Test]
        public void FailureAfterGrowthDiscardsPartialResultAndAllowsReuse()
        {
            using FastSerializer serializer = new(0);
            serializer.Serialize(42);
            SerializerAssert.WriterAction write = (ref FastSerializerWriter writer) =>
            {
                writer.ReserveBytes(8192).Fill(255);
                throw new InvalidOperationException();
            };

            Assert.Throws<InvalidOperationException>(() => serializer.Serialize(write));
            Assert.AreEqual(0, serializer.WrittenCount);
            Assert.GreaterOrEqual(serializer.Capacity, 8192);
            serializer.Serialize(19);
            CollectionAssert.AreEqual(BitConverter.GetBytes(19), serializer.WrittenSpan.ToArray());
        }

        [Test]
        public void RejectsInvalidCapacityAndOversizedReservations()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FastSerializer(-1));
            using FastSerializer serializer = new();
            SerializerAssert.WriterAction write = (ref FastSerializerWriter writer) =>
            {
                writer.WriteUnmanaged(1);
                writer.ReserveBytes(long.MaxValue);
            };
            Assert.Throws<FastSerializerException>(() => serializer.Serialize(write));
            Assert.IsTrue(serializer.WrittenSpan.IsEmpty);
        }

        [Test]
        public void OwnedArraySurvivesReuseAndDisposal()
        {
            FastSerializer serializer = new();
            byte[] bytes = FastSerializer.SerializeToArray(123);
            serializer.Serialize(456);
            serializer.Dispose();
            serializer.Dispose();

            CollectionAssert.AreEqual(BitConverter.GetBytes(123), bytes);
            Assert.AreEqual(123, FastSerializer.Deserialize<int>(bytes));
            Assert.AreEqual(0, serializer.Capacity);
            Assert.Throws<ObjectDisposedException>(() => serializer.Serialize(1));
            Assert.Throws<ObjectDisposedException>(() => serializer.Deserialize<int>());
            Assert.Throws<ObjectDisposedException>(() => serializer.Clear());
        }
    }
}
