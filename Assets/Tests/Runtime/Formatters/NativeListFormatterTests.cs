using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    public class NativeListFormatterTests
    {
        [BurstCompile(CompileSynchronously = true)]
        private struct RoundTripJob : IJob
        {
            [ReadOnly] public NativeList<int> Source;
            public NativeList<int> Destination;
            public NativeArray<byte> Buffer;

            public void Execute()
            {
                NativeListFormatter<int> formatter = default;
                Writer writer = new(Buffer.AsSpan());
                formatter.Serialize(ref writer, Source);
                Reader reader = new(writer.WrittenSpan);
                formatter.Deserialize(ref reader, ref Destination);
            }
        }

        [Test]
        public void RoundTripsInJobAndWritesOnlyActiveElements()
        {
            using NativeList<int> source = new(32, Allocator.TempJob);
            using NativeList<int> destination = new(1, Allocator.TempJob);
            using NativeArray<byte> buffer = new(3 * sizeof(int), Allocator.TempJob);
            source.Add(19);
            source.Add(-7);
            new RoundTripJob { Source = source, Destination = destination, Buffer = buffer }.Schedule().Complete();

            int[] expected = { 19, -7 };
            CollectionAssert.AreEqual(expected, destination.AsArray().ToArray());
            int[] array = Array.Empty<int>();
            Reader reader = new(buffer.AsReadOnlySpan());
            new ArrayFormatter<int>().Deserialize(ref reader, ref array);
            CollectionAssert.AreEqual(expected, array);
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(65)]
        public void ReadsArrayAndRetainsExistingCapacityWhenPossible(int count)
        {
            int[] source = new int[count];
            for (int i = 0; i < count; i++)
            {
                source[i] = i + 1;
            }

            Span<byte> buffer = stackalloc byte[sizeof(int) * (count + 1)];
            Writer writer = new(buffer);
            new ArrayFormatter<int>().Serialize(ref writer, source);

            NativeList<int> destination = new(8, Allocator.Temp);
            try
            {
                destination.ResizeUninitialized(5);
                int capacity = destination.Capacity;
                Reader reader = new(writer.WrittenSpan);
                new NativeListFormatter<int>().Deserialize(ref reader, ref destination);

                CollectionAssert.AreEqual(source, destination.AsArray().ToArray());
                if (count <= capacity)
                {
                    Assert.AreEqual(capacity, destination.Capacity);
                }
                Assert.AreEqual(0, reader.Remaining);
            }
            finally
            {
                destination.Dispose();
            }
        }

        [Test]
        public void RejectsUncreatedListWithoutChoosingAnAllocator()
        {
            NativeList<int> list = default;
            Assert.Throws<InvalidOperationException>(() =>
            {
                Writer writer = new(new byte[4]);
                new NativeListFormatter<int>().Serialize(ref writer, list);
            });
            Assert.Throws<InvalidOperationException>(() =>
            {
                Reader reader = new(new byte[4]);
                new NativeListFormatter<int>().Deserialize(ref reader, ref list);
            });
            Assert.IsFalse(list.IsCreated);
        }

        [Test]
        public void RejectsTruncatedPayloadBeforeResizing()
        {
            NativeList<int> destination = new(Allocator.Temp);
            try
            {
                destination.Add(42);
                Assert.Throws<FastSerializerException>(() =>
                {
                    Reader reader = new(BitConverter.GetBytes(int.MaxValue));
                    new NativeListFormatter<int>().Deserialize(ref reader, ref destination);
                });
                Assert.AreEqual(1, destination.Length);
                Assert.AreEqual(42, destination[0]);
            }
            finally
            {
                destination.Dispose();
            }
        }
    }
}
