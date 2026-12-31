using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;

namespace CathodeAnode.FastSerializer.Tests
{
    [FastSerializable]
    internal partial struct GeneratedPoint
    {
        public int X;
        [NonSerialized] public int Excluded;
        public int Y { get; set; }
        [field: NonSerialized] public int Transient { get; set; }
        public int LocalState { get; private set; }

        public void SetLocalState(int value) => LocalState = value;
    }

    [FastSerializable]
    internal partial class GeneratedMessage
    {
        public string Text;
        public GeneratedPoint Point { get; set; }
        public List<int> Scores { get; set; }
        public Dictionary<int, int> Values;
        public int? Optional;
    }

    [FastSerializable]
    internal partial struct GeneratedBlittable
    {
        public int Id;
        public bool Active;
    }

    [FastSerializable(AllowBlit = false)]
    internal partial struct GeneratedPackedStruct
    {
        public int Id;
        public bool Active;
    }

    [FastSerializable]
    internal partial class GeneratedMixedStrings
    {
        public string Utf8Text;

        [FastFormatter(typeof(Utf16StringFormatter))]
        public string Utf16Text;
    }

    [FastSerializable]
    internal partial struct GeneratedSnapshot
    {
        public GeneratedPoint Point;
        public FixedString32Bytes Name;
        public NativeList<int> Samples;
        public int? Optional;
    }

    public class GeneratedSerializerTests
    {
        private struct JobResult
        {
            public GeneratedPoint Point;
            public FixedString32Bytes Name;
            public int? Optional;
            public bool RanWithBurst;
        }

        [BurstCompile(CompileSynchronously = true)]
        private struct RoundTripJob : IJob
        {
            public NativeArray<byte> Buffer;
            public NativeReference<JobResult> Result;
            [ReadOnly] public NativeList<int> Source;
            public NativeList<int> Destination;

            public void Execute()
            {
                bool compiled = true;
                SerializerAssert.MarkManaged(ref compiled);

                GeneratedSnapshot source = new()
                {
                    Point = new GeneratedPoint { X = 1, Y = 2, Excluded = 3 },
                    Samples = Source,
                    Optional = 15
                };
                source.Name.AppendRawByte((byte)'A');
                FastSerializerWriter writer = new(Buffer.AsSpan());
                GeneratedSnapshot.Serialize(ref writer, in source);

                GeneratedSnapshot destination = new()
                {
                    Point = new GeneratedPoint { Excluded = 42, Transient = 10 },
                    Samples = Destination
                };
                destination.Point.SetLocalState(7);
                FastSerializerReader reader = new(writer.WrittenSpan);
                GeneratedSnapshot.Deserialize(ref reader, ref destination);
                Result.Value = new JobResult
                {
                    Point = destination.Point,
                    Name = destination.Name,
                    Optional = destination.Optional,
                    RanWithBurst = compiled
                };
            }
        }

        [Test]
        public void JobOnlyCopiesSelectedMembers()
        {
            using NativeArray<byte> buffer = new(6 * sizeof(int) + 2, Allocator.TempJob);
            using NativeReference<JobResult> result = new(Allocator.TempJob);
            using NativeList<int> source = new(Allocator.TempJob);
            using NativeList<int> destination = new(Allocator.TempJob);
            source.Add(123);
            new RoundTripJob
            {
                Buffer = buffer,
                Result = result,
                Source = source,
                Destination = destination
            }.Schedule().Complete();

            Assert.AreEqual(BurstCompiler.IsEnabled, result.Value.RanWithBurst);
            CollectionAssert.AreEqual(new[] { 123 }, destination.AsArray().ToArray());
            Assert.AreEqual("A", result.Value.Name.ToString());
            Assert.AreEqual(15, result.Value.Optional);
            Assert.AreEqual(1, result.Value.Point.X);
            Assert.AreEqual(2, result.Value.Point.Y);
            Assert.AreEqual(42, result.Value.Point.Excluded);
            Assert.AreEqual(7, result.Value.Point.LocalState);
            Assert.AreEqual(10, result.Value.Point.Transient);
        }

        [Test]
        public void ManagedLookupUsesGeneratedFormattersAndReusesProperties()
        {
            Assert.IsInstanceOf<GeneratedPoint.Formatter>(FormatterProvider.Get<GeneratedPoint>());
            GeneratedMessage source = new()
            {
                Text = "hello",
                Point = new GeneratedPoint { X = -1, Y = 2, Excluded = 99 },
                Scores = new List<int> { 4, 5 },
                Values = new Dictionary<int, int> { [6] = 7 },
                Optional = 8
            };
            FastSerializerWriter writer = new(stackalloc byte[128]);
            FastSerializer.Serialize(ref writer, source);

            List<int> scores = new() { 100 };
            GeneratedMessage destination = new() { Scores = scores };
            FastSerializerReader reader = new(writer.WrittenSpan);
            FastSerializer.Deserialize(ref reader, ref destination);

            Assert.AreEqual(source.Text, destination.Text);
            Assert.AreEqual(-1, destination.Point.X);
            Assert.AreEqual(2, destination.Point.Y);
            Assert.AreEqual(0, destination.Point.Excluded);
            Assert.AreSame(scores, destination.Scores);
            CollectionAssert.AreEqual(source.Scores, destination.Scores);
            Assert.AreEqual(7, destination.Values[6]);
            Assert.AreEqual(8, destination.Optional);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void ReadsNullAndCreatesMissingInstances()
        {
            FastSerializerWriter writer = new(stackalloc byte[64]);
            GeneratedMessage.Serialize(ref writer, null);
            GeneratedMessage.Serialize(ref writer, new GeneratedMessage { Text = "new" });

            GeneratedMessage destination = new();
            FastSerializerReader reader = new(writer.WrittenSpan);
            GeneratedMessage.Deserialize(ref reader, ref destination);
            Assert.IsNull(destination);
            GeneratedMessage.Deserialize(ref reader, ref destination);
            Assert.AreEqual("new", destination.Text);
            Assert.IsNull(destination.Optional);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void BlitAndPackedStructRespectAllowBlit()
        {
            GeneratedBlittable blitSource = new() { Id = 99, Active = true };
            Assert.AreEqual(UnsafeUtility.SizeOf<GeneratedBlittable>(), SerializerAssert.Write<GeneratedBlittable.Formatter, GeneratedBlittable>(blitSource, 32).Length);
            SerializerAssert.RoundTrip<GeneratedBlittable.Formatter, GeneratedBlittable>(blitSource);

            GeneratedPackedStruct packedSource = new() { Id = 99, Active = true };
            Assert.AreEqual(sizeof(int) + sizeof(bool), SerializerAssert.Write<GeneratedPackedStruct.Formatter, GeneratedPackedStruct>(packedSource, 32).Length);
            SerializerAssert.RoundTrip<GeneratedPackedStruct.Formatter, GeneratedPackedStruct>(packedSource);
        }

        [Test]
        public void SupportsPerMemberCustomFormatterAttribute()
        {
            const string Text = "Hello";
            GeneratedMixedStrings source = new() { Utf8Text = Text, Utf16Text = Text };
            byte[] bytes = SerializerAssert.Write<GeneratedMixedStrings.Formatter, GeneratedMixedStrings>(source, 64);

            // 1 (not null) + 4 + 5 (UTF-8) + 4 + 10 (UTF-16) = 24 bytes.
            Assert.AreEqual(1 + sizeof(int) + 5 + sizeof(int) + 10, bytes.Length);
            SerializerAssert.RoundTrip<GeneratedMixedStrings.Formatter, GeneratedMixedStrings>(
                source,
                equal: (e, a) =>
                {
                    Assert.AreEqual(e.Utf8Text, a.Utf8Text);
                    Assert.AreEqual(e.Utf16Text, a.Utf16Text);
                });
        }
    }
}
