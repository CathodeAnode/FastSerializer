using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests.Formatters
{
    [FastSerializable]
    internal partial class CollectionData
    {
        public List<string> Names;
        public List<List<int>> Groups;
        public GeneratedPoint[] Points;
        public List<GeneratedMessage> Messages;
        public Dictionary<string, GeneratedPoint> Lookup;
        public int?[] Optional;
        public GeneratedPoint? Origin;
        public List<FixedString32Bytes> Labels;
    }

    [FastSerializable]
    internal partial class Sequences
    {
        public HashSet<string> Set;
        public SortedSet<int> Ordered;
        public SortedDictionary<string, int> Map;
        public LinkedList<string> Linked;
        public Queue<int> Queue;
        public Stack<int> Stack;
        public ArraySegment<int> Segment;
        public Memory<int> Writable;
        public ReadOnlyMemory<string> ReadOnly;
    }

    public class ManagedCollectionTests
    {
        [Test]
        public void NestedFormattersPreserveSelectedFieldsAndReuseObjects()
        {
            GeneratedPoint point = new() { X = 3, Y = 7, Excluded = 99 };
            CollectionData source = new()
            {
                Names = new() { null, "", "hello" },
                Groups = new() { new() { 1, 2 }, null, new() },
                Points = new[] { point },
                Messages = new() { new GeneratedMessage { Text = "abc" }, null },
                Lookup = new() { ["key"] = point },
                Optional = new int?[] { null, 4 },
                Origin = point,
                Labels = new() { new FixedString32Bytes("hi") }
            };

            GeneratedMessage existing = new();
            CollectionData destination = new()
            {
                Messages = new() { existing, new(), new() },
                Points = new[] { new GeneratedPoint { Excluded = 12 } }
            };
            Writer writer = new(stackalloc byte[512]);
            CollectionData.Serialize(ref writer, source);
            Reader reader = new(writer.WrittenSpan);
            CollectionData.Deserialize(ref reader, ref destination);
            Assert.AreEqual(0, reader.Remaining);
            CollectionAssert.AreEqual(source.Names, destination.Names);
            CollectionAssert.AreEqual(source.Groups[0], destination.Groups[0]);
            Assert.IsNull(destination.Groups[1]);
            Assert.IsEmpty(destination.Groups[2]);
            Assert.AreEqual(7, destination.Points[0].Y);
            Assert.AreEqual(12, destination.Points[0].Excluded);
            Assert.AreEqual(2, destination.Messages.Count);
            Assert.AreSame(existing, destination.Messages[0]);
            Assert.AreEqual("abc", existing.Text);
            Assert.IsNull(destination.Messages[1]);
            Assert.AreEqual(3, destination.Lookup["key"].X);
            Assert.AreEqual(0, destination.Lookup["key"].Excluded);
            CollectionAssert.AreEqual(source.Optional, destination.Optional);
            Assert.AreEqual(0, destination.Origin.Value.Excluded);
            Assert.AreEqual("hi", destination.Labels[0].ToString());

            Writer dynamicWriter = new(stackalloc byte[512]);
            dynamicWriter.WriteUnmanaged(true);
            Serializer.Serialize(ref dynamicWriter, source.Names);
            Serializer.Serialize(ref dynamicWriter, source.Groups);
            Serializer.Serialize(ref dynamicWriter, source.Points);
            Serializer.Serialize(ref dynamicWriter, source.Messages);
            Serializer.Serialize(ref dynamicWriter, source.Lookup);
            Serializer.Serialize(ref dynamicWriter, source.Optional);
            Serializer.Serialize(ref dynamicWriter, source.Origin);
            Serializer.Serialize(ref dynamicWriter, source.Labels);
            CollectionAssert.AreEqual(writer.WrittenSpan.ToArray(), dynamicWriter.WrittenSpan.ToArray());
        }

        [Test]
        public void GeneratedSequencesPreserveOrderAndOnlyWriteActiveRanges()
        {
            int[] items = { -1, 2, 3, -4 };
            Sequences source = new()
            {
                Set = new() { "one", "two" },
                Ordered = new() { 7, 1 },
                Map = new() { ["b"] = 2, ["a"] = 1 },
                Linked = new(new[] { "first", "last" }),
                Queue = new(items),
                Stack = new(items),
                Segment = new(items, 1, 2),
                Writable = items.AsMemory(1, 2),
                ReadOnly = new[] { "zero", null, "two" }
            };

            int[] storage = { 10, 11, 12, 13, 14, 15 };
            Sequences destination = new()
            {
                Segment = new(storage, 1, 2),
                Writable = storage.AsMemory(3, 2)
            };
            Writer writer = new(stackalloc byte[512]);
            Sequences.Serialize(ref writer, source);
            Reader reader = new(writer.WrittenSpan);
            Sequences.Deserialize(ref reader, ref destination);
            Assert.AreEqual(0, reader.Remaining);
            CollectionAssert.AreEquivalent(source.Set, destination.Set);
            CollectionAssert.AreEqual(source.Ordered, destination.Ordered);
            CollectionAssert.AreEqual(source.Map, destination.Map);
            CollectionAssert.AreEqual(source.Linked, destination.Linked);
            CollectionAssert.AreEqual(source.Queue, destination.Queue);
            CollectionAssert.AreEqual(source.Stack, destination.Stack);
            CollectionAssert.AreEqual(new[] { 10, 2, 3, 2, 3, 15 }, storage);
            CollectionAssert.AreEqual(source.ReadOnly.ToArray(), destination.ReadOnly.ToArray());
        }

        [Test]
        public void RegistryRoundTripsSequences()
        {
            int[] data = { 2, 5, 7 };
            CollectionAssert.AreEqual(data, RoundTrip(new Queue<int>(data)));
            CollectionAssert.AreEqual(new[] { 7, 5, 2 }, RoundTrip(new Stack<int>(data)));
            CollectionAssert.AreEqual(data, RoundTrip(new LinkedList<int>(data)));
            CollectionAssert.AreEquivalent(data, RoundTrip(new HashSet<int>(data)));
            CollectionAssert.AreEqual(data, RoundTrip(new SortedSet<int>(data)));
            Assert.AreEqual(5, RoundTrip(new SortedDictionary<string, int> { ["a"] = 5 })["a"]);
            CollectionAssert.AreEqual(data, RoundTrip(new ArraySegment<int>(data)));
            CollectionAssert.AreEqual(data, RoundTrip(new Memory<int>(data)).ToArray());
            CollectionAssert.AreEqual(data, RoundTrip(new ReadOnlyMemory<int>(data)).ToArray());
            Assert.IsNull(RoundTrip<Queue<int>>(null));
            Assert.IsNull(RoundTrip<Stack<string>>(null));
            Assert.IsEmpty(RoundTrip(new HashSet<int>()));
            Assert.IsEmpty(RoundTrip(new List<string>()));
        }

        private static T RoundTrip<T>(T value)
        {
            Writer writer = new(stackalloc byte[256]);
            Serializer.Serialize(ref writer, in value);
            T result = default;
            Reader reader = new(writer.WrittenSpan);
            Serializer.Deserialize(ref reader, ref result);
            Assert.AreEqual(0, reader.Remaining);
            return result;
        }
    }
}
