using System;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace CathodeAnode.FastSerializer.Tests
{
    public class WriterTests
    {
        [BurstCompile(CompileSynchronously = true)]
        private struct AppendJob : IJob
        {
            public NativeList<byte> Buffer;
            public NativeReference<bool> RanWithBurst;

            public void Execute()
            {
                bool compiled = true;
                SerializerAssert.MarkManaged(ref compiled);
                RanWithBurst.Value = compiled;

                FastSerializerWriter writer = new(Buffer);
                GeneratedPoint point = new() { X = 42, Y = -123 };
                GeneratedPoint.Serialize(ref writer, in point);
                writer.WriteUnmanaged((byte)7);
                writer.WriteBytes(writer.WrittenSpan.Slice(0, 1));
            }
        }

        [Test]
        public void AppendsAndGrowsCallerOwnedListInBurst()
        {
            using NativeList<byte> buffer = new(8, Allocator.TempJob);
            using NativeReference<bool> compiled = new(Allocator.TempJob);
            int prefixLength = buffer.Capacity;
            buffer.ResizeUninitialized(prefixLength);
            buffer.AsArray().AsSpan().Fill(0xCC);
            new AppendJob { Buffer = buffer, RanWithBurst = compiled }.Schedule().Complete();

            Assert.AreEqual(BurstCompiler.IsEnabled, compiled.Value);
            Assert.AreEqual(prefixLength + 2 * sizeof(int) + 2, buffer.Length);
            Assert.AreEqual(0xCC, buffer[prefixLength - 1]);
            FastSerializerReader reader = new(buffer.AsArray().AsReadOnlySpan().Slice(prefixLength));
            Assert.AreEqual(42, reader.ReadUnmanaged<int>());
            Assert.AreEqual(-123, reader.ReadUnmanaged<int>());
            Assert.AreEqual(7, reader.ReadUnmanaged<byte>());
            Assert.AreEqual(0xCC, reader.ReadUnmanaged<byte>());
        }

#if ENABLE_UNITY_COLLECTIONS_CHECKS
        [Test]
        public void GrowthInvalidatesExistingNativeArrayViews()
        {
            using NativeList<byte> buffer = new(8, Allocator.TempJob);
            FastSerializerWriter writer = new(buffer);
            writer.ReserveBytes(writer.Remaining).Clear();
            NativeArray<byte> view = buffer.AsArray();
            Assert.IsTrue(writer.ReserveBytes(0).IsEmpty);
            Assert.AreEqual(0, view[0]);
            writer.WriteUnmanaged(42);

            Assert.Catch<InvalidOperationException>(() => _ = view[0]);
        }
#endif

        [Test]
        public void AppendsFromItsOwnStorageAcrossReallocations()
        {
            using NativeList<byte> buffer = new(8, Allocator.Temp);
            FastSerializerWriter writer = new(buffer);
            writer.ReserveBytes(writer.Remaining).Fill(0xAA);
            buffer.ElementAt(1) = 42;
            int length = writer.WrittenCount;
            writer.WriteBytes(writer.WrittenSpan.Slice(1, 3));
            Assert.AreEqual(42, buffer[length]);
            Assert.AreEqual(0xAA, buffer[length + 2]);
            writer.ReserveBytes(writer.Remaining).Fill(0);
            writer.WriteUnmanaged(in writer.WrittenSpan[1]);
            Assert.AreEqual(42, buffer[buffer.Length - 1]);
        }

        [Test]
        public void ListLengthTracksEachWriteAndRejectsOverflow()
        {
            using NativeList<byte> buffer = new(8, Allocator.Temp);
            buffer.Add(1);
            FastSerializerWriter writer = new(buffer);
            Assert.AreEqual(1, writer.WrittenCount);
            Assert.AreEqual(buffer.Capacity - 1, writer.Remaining);
            writer.ReserveBytes(2L).Fill(2);
            Assert.AreEqual(3, buffer.Length);
            writer.WriteBytes(new byte[] { 3, 4 });
            SerializerAssert.Throws<FastSerializerException>(ref writer, (ref FastSerializerWriter w) => w.ReserveBytes(int.MaxValue));
            SerializerAssert.Throws<ArgumentOutOfRangeException>(ref writer, (ref FastSerializerWriter w) => w.ReserveBytes(-1));
            Assert.AreEqual(5, buffer.Length);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 2, 3, 4 }, writer.WrittenSpan.ToArray());
        }

        [Test]
        public void RejectsUncreatedNativeList()
        {
            Assert.Throws<InvalidOperationException>(() => new FastSerializerWriter(default(NativeList<byte>)));
        }

        [Test]
        public void ReserveBytesReturnsWritableSliceAndAdvancesWriter()
        {
            FastSerializerWriter writer = new(stackalloc byte[4]);
            writer.WriteUnmanaged((byte)1);
            Span<byte> bytes = writer.ReserveBytes(2);
            Assert.AreEqual(2, bytes.Length);
            Assert.AreEqual(3, writer.WrittenCount);
            bytes.Fill(2);
            writer.ReserveBytes(1)[0] = 3;

            Assert.IsTrue(writer.ReserveBytes(0).IsEmpty);
            Assert.AreEqual(0, writer.Remaining);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 2, 3 }, writer.WrittenSpan.ToArray());
        }

        [Test]
        public void NegativeReservationRejectsCountWithoutAdvancing()
        {
            FastSerializerWriter writer = new(stackalloc byte[4]);
            ArgumentOutOfRangeException error = SerializerAssert.Throws<ArgumentOutOfRangeException>(
                ref writer,
                (ref FastSerializerWriter w) => w.ReserveBytes(-1));

            Assert.AreEqual("count", error.ParamName);
            Assert.AreEqual(0, writer.WrittenCount);
        }

        [TestCase(4L)]
        [TestCase(4_294_967_297L)]
        public void InsufficientSpaceReportsByteCountsAndLeavesWriterUnchanged(long count)
        {
            byte[] buffer = { 0, 2, 3, 4 };
            FastSerializerWriter writer = new(buffer);
            writer.WriteUnmanaged((byte)1);
            FastSerializerException error = SerializerAssert.Throws<FastSerializerException>(
                ref writer,
                (ref FastSerializerWriter w) => w.ReserveBytes(count));

            StringAssert.Contains($"{count} bytes", error.Message);
            StringAssert.Contains("3 remain", error.Message);
            Assert.AreEqual(1, writer.WrittenCount);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, buffer);
        }

        [Test]
        public void WriteBytesAndUnmanagedAdvancesPosition()
        {
            const int Value = -100;
            FastSerializerWriter writer = new(stackalloc byte[8]);
            writer.WriteUnmanaged((byte)42);
            writer.WriteUnmanaged(Value);
            writer.WriteBytes(new byte[] { 1, 2 });

            Assert.AreEqual(7, writer.WrittenCount);
            Assert.AreEqual(1, writer.Remaining);
            Assert.AreEqual(42, writer.WrittenSpan[0]);
            CollectionAssert.AreEqual(BitConverter.GetBytes(Value), writer.WrittenSpan.Slice(1, sizeof(int)).ToArray());
            CollectionAssert.AreEqual(new byte[] { 1, 2 }, writer.WrittenSpan.Slice(5, 2).ToArray());
        }

        [Test]
        public void WriteEmptyOnEmptyBufferSucceeds()
        {
            FastSerializerWriter writer = new(Span<byte>.Empty);
            writer.WriteBytes(ReadOnlySpan<byte>.Empty);
            Assert.AreEqual(0, writer.WrittenCount);
            Assert.AreEqual(0, writer.Remaining);
            Assert.IsTrue(writer.WrittenSpan.IsEmpty);
        }

        [Test]
        public void WritePastCapacityThrowsWithoutAdvancing()
        {
            byte[] buffer = { 0xAA, 0xBB };
            FastSerializerWriter writer = new(buffer);
            writer.WriteBytes(new byte[] { 1 });

            SerializerAssert.Throws<FastSerializerException>(
                ref writer,
                (ref FastSerializerWriter w) => w.WriteBytes(new byte[] { 2, 3 }));

            Assert.AreEqual(1, writer.WrittenCount);
            Assert.AreEqual(1, writer.Remaining);
            CollectionAssert.AreEqual(new byte[] { 1, 0xBB }, buffer);
        }
    }
}
