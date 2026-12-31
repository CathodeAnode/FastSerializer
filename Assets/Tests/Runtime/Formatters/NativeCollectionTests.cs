using System;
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
        private static readonly string[] s_checks =
        {
            "Remaining", "Fixed", "Text", "Array", "Slice", "Map", "ParallelMap", "Set",
            "ParallelSet", "Queue", "Number", "Bits", "Points", "Words", "Labels", "Lookup"
        };

        [BurstCompile(CompileSynchronously = true)]
        private struct NativeRoundTrip : IJob
        {
            public NativeArray<byte> Buffer;
            public NativeReference<int> PassedMask;
            public NativeReference<bool> RanWithBurst;

            public void Execute()
            {
                bool compiled = true;
                SerializerAssert.MarkManaged(ref compiled);
                RanWithBurst.Value = compiled;

                NativeArray<int> sliceBacking = new(1, Allocator.Temp);
                NativeData data = new()
                {
                    Array = new NativeArray<int>(3, Allocator.Temp),
                    Slice = new NativeSlice<int>(sliceBacking, 0, 1),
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

                try
                {
                    data.Fixed.Add(11);
                    data.Text.AppendRawByte(65);
                    GeneratedPoint point = new() { X = 100, Y = 200, Excluded = 300 };
                    data.Points.Add(point);
                    data.Words[0] = data.Text;
                    data.Lookup.Add(data.Text, point);
                    data.Labels.Add(data.Text);
                    data.Array[1] = 13;
                    sliceBacking[0] = 17;
                    data.Map.Add(1, 12);
                    data.ParallelMap.Add(2, 14);
                    data.Set.Add(5);
                    data.ParallelSet.Add(6);
                    data.Queue.Enqueue(7);
                    data.Queue.Enqueue(8);
                    data.Bits.Set(10, true);

                    FastSerializerWriter writer = new(Buffer.AsSpan());
                    NativeData.Serialize(ref writer, in data);

                    data.Fixed.Clear();
                    data.Text.Clear();
                    data.Array[1] = 0;
                    sliceBacking[0] = 0;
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

                    FastSerializerReader reader = new(writer.WrittenSpan);
                    NativeData.Deserialize(ref reader, ref data);

                    int mask = 0;
                    if (reader.Remaining == 0)
                    { mask |= 1 << 0; }
                    if (data.Fixed[0] == 11)
                    { mask |= 1 << 1; }
                    if (data.Text[0] == 65)
                    { mask |= 1 << 2; }
                    if (data.Array[1] == 13)
                    { mask |= 1 << 3; }
                    if (data.Slice[0] == 17)
                    { mask |= 1 << 4; }
                    if (data.Map[1] == 12)
                    { mask |= 1 << 5; }
                    if (data.ParallelMap[2] == 14)
                    { mask |= 1 << 6; }
                    if (data.Set.Contains(5))
                    { mask |= 1 << 7; }
                    if (data.ParallelSet.Contains(6))
                    { mask |= 1 << 8; }
                    if (data.Queue.Count == 2 && data.Queue.Dequeue() == 7 && data.Queue.Dequeue() == 8)
                    { mask |= 1 << 9; }
                    if (data.Number.Value == 10)
                    { mask |= 1 << 10; }
                    if (data.Bits.IsSet(10))
                    { mask |= 1 << 11; }
                    if (data.Points[0].X == 100 && data.Points[0].Excluded == 0)
                    { mask |= 1 << 12; }
                    if (data.Words[0].Length == 1 && data.Words[0][0] == 65)
                    { mask |= 1 << 13; }
                    if (data.Labels[0][0] == 65)
                    { mask |= 1 << 14; }
                    if (data.Lookup[data.Text].Y == 200 && data.Lookup[data.Text].Excluded == 0)
                    { mask |= 1 << 15; }
                    PassedMask.Value = mask;
                }
                finally
                {
                    sliceBacking.Dispose();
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
        }

        [Test]
        public void GeneratedNativeFormattersRunInBurst()
        {
            using NativeArray<byte> buffer = new(256, Allocator.TempJob);
            using NativeReference<int> passedMask = new(Allocator.TempJob);
            using NativeReference<bool> ranWithBurst = new(Allocator.TempJob);
            new NativeRoundTrip { Buffer = buffer, PassedMask = passedMask, RanWithBurst = ranWithBurst }.Schedule().Complete();

            Assert.AreEqual(BurstCompiler.IsEnabled, ranWithBurst.Value);
            for (int i = 0; i < s_checks.Length; i++)
            {
                Assert.AreNotEqual(0, passedMask.Value & (1 << i), $"Failed native check: {s_checks[i]}");
            }
        }

        [Test]
        public void NativeArrayMustBeCreatedWithMatchingLength()
        {
            NativeArray<int> uncreated = default;
            byte[] bytes = BitConverter.GetBytes(2);
            FastSerializerReader reader = new(bytes);
            SerializerAssert.Throws<InvalidOperationException>(
                ref reader,
                (ref FastSerializerReader r) => FastSerializer.Deserialize(ref r, ref uncreated));

            using NativeArray<int> destination = new(1, Allocator.Temp);
            NativeArray<int> target = destination;
            target[0] = 99;
            reader = new FastSerializerReader(bytes);
            SerializerAssert.Throws<FastSerializerException>(
                ref reader,
                (ref FastSerializerReader r) => FastSerializer.Deserialize(ref r, ref target));
            Assert.AreEqual(99, target[0]);
        }

        [Test]
        public void FixedTypesShareFormatAcrossCapacities()
        {
            FastSerializerWriter writer = new(stackalloc byte[32]);
            FixedString32Bytes text = new("À🚀");
            FastSerializer.Serialize(ref writer, text);
            FixedList32Bytes<byte> bytes = default;
            FastSerializerReader reader = new(writer.WrittenSpan);
            FastSerializer.Deserialize(ref reader, ref bytes);
            Assert.AreEqual(0, reader.Remaining);
            Assert.AreEqual(text.Length, bytes.Length);

            FastSerializerWriter copy = new(stackalloc byte[32]);
            FastSerializer.Serialize(ref copy, bytes);
            FastSerializerReader input = new(copy.WrittenSpan);
            FixedString64Bytes widerText = new("previous value");
            FastSerializer.Deserialize(ref input, ref widerText);
            Assert.AreEqual(0, input.Remaining);
            Assert.AreEqual(text.ToString(), widerText.ToString());

            FixedList32Bytes<int> ints = default;
            while (ints.Length < ints.Capacity)
            {
                ints.Add(ints.Length + 1);
            }
            FastSerializerWriter intWriter = new(stackalloc byte[64]);
            FastSerializer.Serialize(ref intWriter, ints);
            FixedList128Bytes<int> widerInts = default;
            FastSerializerReader intReader = new(intWriter.WrittenSpan);
            FastSerializer.Deserialize(ref intReader, ref widerInts);
            Assert.AreEqual(0, intReader.Remaining);
            CollectionAssert.AreEqual(ints, widerInts);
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
            FastSerializerWriter writer = new(stackalloc byte[12]);
            FastSerializer.Serialize(ref writer, slice);

            NativeSlice<int> target = new NativeSlice<TestPoint>(points).SliceWithStride<int>(0);
            FastSerializerReader reader = new(writer.WrittenSpan);
            FastSerializer.Deserialize(ref reader, ref target);
            Assert.AreEqual(2, points[0].X);
            Assert.AreEqual(4, points[1].X);
            Assert.AreEqual(2, points[0].Y);
            Assert.AreEqual(4, points[1].Y);
            Assert.AreEqual(0, reader.Remaining);
        }

        [TestCase(1)]
        [TestCase(8)]
        [TestCase(13)]
        [TestCase(65)]
        public void BitArrayPacksOnlyActiveBits(int length)
        {
            using NativeBitArray source = new(length, Allocator.Temp);
            using NativeBitArray destination = new(2, Allocator.Temp);
            source.Set(length - 1, true);
            FastSerializerWriter writer = new(stackalloc byte[32]);
            FastSerializer.Serialize(ref writer, source);
            Assert.AreEqual(4 + (length + 7) / 8, writer.WrittenCount);

            NativeBitArray target = destination;
            FastSerializerReader reader = new(writer.WrittenSpan);
            FastSerializer.Deserialize(ref reader, ref target);
            Assert.AreEqual(length, target.Length);
            Assert.AreEqual(0, reader.Remaining);
            for (int i = 0; i < length; i++)
            {
                Assert.AreEqual(i == length - 1, target.IsSet(i));
            }
        }
    }
}
