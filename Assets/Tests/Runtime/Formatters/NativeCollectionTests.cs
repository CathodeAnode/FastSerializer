using System;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    [FastSerializable]
    internal partial struct NativeData
    {
        public FixedList64Bytes<int> Fixed;
        public FixedString32Bytes Text;
        public NativeArray<int> Array;
        public NativeSlice<int> Slice;
        public NativeHashMap<int, long> Map;
        public NativeParallelHashMap<int, long> ParallelMap;
        public NativeHashSet<int> Set;
        public NativeParallelHashSet<int> ParallelSet;
        public NativeQueue<int> Queue;
        public NativeReference<int> Number;
        public NativeBitArray Bits;
        public NativeList<GeneratedPoint> Points;
        public NativeArray<FixedString32Bytes> Words;
        public NativeHashMap<FixedString32Bytes, GeneratedPoint> Lookup;
        public FixedList128Bytes<FixedString32Bytes> Labels;
    }

    public class NativeCollectionTests
    {
        [BurstCompile(CompileSynchronously = true)]
        private struct NativeRoundTrip : IJob
        {
            public NativeArray<byte> Buffer;
            public NativeReference<int> Result;

            [BurstDiscard]
            private static void MarkManaged(ref bool compiled) => compiled = false;

            public void Execute()
            {
                bool compiled = true;
                MarkManaged(ref compiled);
                NativeData data = new()
                {
                    Array = new NativeArray<int>(3, Allocator.Temp),
                    Map = new NativeHashMap<int, long>(1, Allocator.Temp),
                    ParallelMap = new NativeParallelHashMap<int, long>(1, Allocator.Temp),
                    Set = new NativeHashSet<int>(1, Allocator.Temp),
                    ParallelSet = new NativeParallelHashSet<int>(1, Allocator.Temp),
                    Queue = new NativeQueue<int>(Allocator.Temp),
                    Number = new NativeReference<int>(10, Allocator.Temp),
                    Points = new NativeList<GeneratedPoint>(Allocator.Temp),
                    Words = new NativeArray<FixedString32Bytes>(1, Allocator.Temp),
                    Lookup = new NativeHashMap<FixedString32Bytes, GeneratedPoint>(1, Allocator.Temp),
                    Bits = new NativeBitArray(11, Allocator.Temp)
                };
                data.Fixed.Add(11);
                data.Text.AppendRawByte(65);
                GeneratedPoint point = new() { X = 100, Y = 200, Excluded = 300 };
                data.Points.Add(point);
                data.Words[0] = data.Text;
                data.Lookup.Add(data.Text, point);
                data.Labels.Add(data.Text);
                data.Array[1] = 13;
                data.Slice = new NativeSlice<int>(data.Array, 1, 1);
                data.Map.Add(1, 12);
                data.ParallelMap.Add(2, 14);
                data.Set.Add(5);
                data.ParallelSet.Add(6);
                data.Queue.Enqueue(7);
                data.Queue.Enqueue(8);
                data.Bits.Set(10, true);

                Writer writer = new(Buffer.AsSpan());
                NativeData.Serialize(ref writer, in data);
                data.Fixed.Clear();
                data.Text.Clear();
                data.Array[1] = 0;
                data.Map.Clear();
                data.ParallelMap.Clear();
                data.Set.Clear();
                data.ParallelSet.Clear();
                data.Queue.Clear();
                data.Number.Value = 0;
                data.Bits.Clear();
                data.Points.Clear();
                data.Words[0] = default;
                data.Lookup.Clear();
                data.Labels.Clear();
                Reader reader = new(writer.WrittenSpan);
                NativeData.Deserialize(ref reader, ref data);
                if (reader.Remaining == 0 && data.Fixed[0] == 11 && data.Text[0] == 65 &&
                    data.Slice[0] == 13 && data.Map[1] == 12 && data.ParallelMap[2] == 14 &&
                    data.Set.Contains(5) && data.ParallelSet.Contains(6) && data.Queue.Count == 2 &&
                    data.Queue.Dequeue() == 7 && data.Queue.Dequeue() == 8 &&
                    data.Number.Value == 10 && data.Bits.IsSet(10) &&
                    data.Points[0].X == 100 && data.Points[0].Excluded == 0 &&
                    data.Words[0].Length == 1 && data.Labels[0][0] == 65 &&
                    data.Lookup[data.Text].Y == 200 && data.Lookup[data.Text].Excluded == 0)
                {
                    Result.Value = compiled ? 2 : 1;
                }

                data.Array.Dispose();
                data.Map.Dispose();
                data.ParallelMap.Dispose();
                data.Set.Dispose();
                data.ParallelSet.Dispose();
                data.Queue.Dispose();
                data.Number.Dispose();
                data.Bits.Dispose();
                data.Points.Dispose();
                data.Words.Dispose();
                data.Lookup.Dispose();
            }
        }

        [Test]
        public void GeneratedNativeFormattersRunInBurst()
        {
            using NativeArray<byte> buffer = new(256, Allocator.TempJob);
            using NativeReference<int> result = new(Allocator.TempJob);
            new NativeRoundTrip { Buffer = buffer, Result = result }.Schedule().Complete();
            Assert.AreEqual(BurstCompiler.IsEnabled ? 2 : 1, result.Value);
        }

        [Test]
        public void ResolvesNativeFormatters()
        {
            Assert.IsInstanceOf<NativeArrayFormatter<int>>(FormatterProvider.Get<NativeArray<int>>());
            Assert.IsInstanceOf<NativeSliceFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeSlice<int>>());
            Assert.IsInstanceOf<NativeQueueFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeQueue<int>>());
            Assert.IsInstanceOf<NativeReferenceFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeReference<int>>());
            Assert.IsInstanceOf<NativeHashSetFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeHashSet<int>>());
            Assert.IsInstanceOf<NativeParallelHashSetFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeParallelHashSet<int>>());
            Assert.IsInstanceOf<NativeHashMapFormatter<int, long, UnmanagedFormatter<int>, UnmanagedFormatter<long>>>(FormatterProvider.Get<NativeHashMap<int, long>>());
            Assert.IsInstanceOf<NativeParallelHashMapFormatter<int, long, UnmanagedFormatter<int>, UnmanagedFormatter<long>>>(FormatterProvider.Get<NativeParallelHashMap<int, long>>());
            Assert.IsInstanceOf<NativeBitArrayFormatter>(FormatterProvider.Get<NativeBitArray>());
        }

        [Test]
        public void NativeArrayMustBeCreatedWithMatchingLength()
        {
            NativeArray<int> destination = default;
            byte[] bytes = BitConverter.GetBytes(2);
            Assert.Throws<InvalidOperationException>(() =>
            {
                Reader reader = new(bytes);
                Serializer.Deserialize(ref reader, ref destination);
            });

            destination = new NativeArray<int>(1, Allocator.Temp);
            try
            {
                destination[0] = 99;
                Assert.Throws<FastSerializerException>(() =>
                {
                    Reader reader = new(bytes);
                    Serializer.Deserialize(ref reader, ref destination);
                });
                Assert.AreEqual(99, destination[0]);
            }
            finally
            {
                destination.Dispose();
            }
        }

        [Test]
        public void NativeMapFormatsItsKeysAndValues()
        {
            NativeHashMap<FixedString32Bytes, GeneratedPoint> map = new(1, Allocator.Temp);
            try
            {
                FixedString32Bytes key = new("Hi");
                map.Add(key, new GeneratedPoint { X = 1, Y = 2, Excluded = 3 });
                Writer writer = new(stackalloc byte[64]);
                Serializer.Serialize(ref writer, map);
                Assert.AreEqual(4 * sizeof(int) + 2, writer.WrittenCount);
                Reader reader = new(writer.WrittenSpan);
                Serializer.Deserialize(ref reader, ref map);
                Assert.AreEqual(1, map[key].X);
                Assert.AreEqual(2, map[key].Y);
                Assert.AreEqual(0, map[key].Excluded);
            }
            finally
            {
                map.Dispose();
            }
        }

        [Test]
        public void FixedStringSharesTheFixedByteListFormat()
        {
            Writer writer = new(stackalloc byte[32]);
            FixedString32Bytes text = new("À🚀");
            Serializer.Serialize(ref writer, text);
            FixedList32Bytes<byte> bytes = default;
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref bytes);
            Assert.AreEqual(text.Length, bytes.Length);
            Assert.AreEqual(sizeof(int) + text.Length, writer.WrittenCount);

            Writer copy = new(stackalloc byte[32]);
            Serializer.Serialize(ref copy, bytes);
            Reader input = new(copy.WrittenSpan);
            FixedString64Bytes destination = new("previous value");
            Serializer.Deserialize(ref input, ref destination);
            Assert.AreEqual(text.ToString(), destination.ToString());
        }

        [Test]
        public void FixedListUsesActiveElementsAndRejectsExcessCapacity()
        {
            FixedList32Bytes<int> source = default;
            while (source.Length < source.Capacity)
            {
                source.Add(source.Length + 1);
            }

            Writer writer = new(stackalloc byte[64]);
            Serializer.Serialize(ref writer, source);
            Assert.AreEqual(sizeof(int) * (source.Length + 1), writer.WrittenCount);
            FixedList128Bytes<int> destination = default;
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref destination);
            CollectionAssert.AreEqual(source, destination);
            int length = source.Capacity + 1;
            Assert.Throws<FastSerializerException>(() =>
            {
                Reader invalid = new(BitConverter.GetBytes(length));
                Serializer.Deserialize(ref invalid, ref source);
            });
            Assert.AreEqual(source.Capacity, source.Length);
        }

        [Test]
        public void SlicePreservesStrideAndSurroundingElements()
        {
            using NativeArray<TestPoint> points = new(new[]
            {
                new TestPoint { X = 1, Y = 2 },
                new TestPoint { X = 3, Y = 4 }
            }, Allocator.Temp);
            NativeSlice<int> slice = new NativeSlice<TestPoint>(points).SliceWithStride<int>(sizeof(int));
            Writer writer = new(stackalloc byte[12]);
            Serializer.Serialize(ref writer, slice);
            NativeSlice<int> target = new NativeSlice<TestPoint>(points).SliceWithStride<int>(0);
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref target);
            Assert.AreEqual(2, points[0].X);
            Assert.AreEqual(4, points[1].X);
            Assert.AreEqual(2, points[0].Y);
            Assert.AreEqual(4, points[1].Y);
        }

        [TestCase(1)]
        [TestCase(8)]
        [TestCase(13)]
        [TestCase(65)]
        public void BitArrayPacksOnlyActiveBits(int length)
        {
            using NativeBitArray source = new(length, Allocator.Temp);
            NativeBitArray destination = new(2, Allocator.Temp);
            try
            {
                source.Set(length - 1, true);
                Writer writer = new(stackalloc byte[32]);
                Serializer.Serialize(ref writer, source);
                Assert.AreEqual(4 + (length + 7) / 8, writer.WrittenCount);
                Reader reader = new(writer.WrittenSpan);
                Serializer.Deserialize(ref reader, ref destination);
                Assert.AreEqual(length, destination.Length);
                for (int i = 0; i < length; i++)
                {
                    Assert.AreEqual(i == length - 1, destination.IsSet(i));
                }
            }
            finally
            {
                destination.Dispose();
            }
        }
    }
}
