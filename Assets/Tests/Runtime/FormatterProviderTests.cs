using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer.Formatters;
using NUnit.Framework;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace CathodeAnode.FastSerializer.Tests
{
    public class FormatterProviderTests
    {
        private struct ManagedElement { public string Text { get; set; } }
        private struct NativeOwner { public NativeArray<int> Data { get; set; } }
        private struct Score { public int Value; }
        private struct CustomValue { public string Text; }
        private sealed class Box<T> { }

        private readonly struct ScoreFormatter : IFormatter<Score>
        {
            public void Serialize(ref FastSerializerWriter writer, in Score value) => writer.WriteUnmanaged((byte)value.Value);
            public void Deserialize(ref FastSerializerReader reader, ref Score value) => value.Value = reader.ReadUnmanaged<byte>();
        }

        private sealed class OffsetFormatter : IFormatter<CustomValue>
        {
            private readonly int _offset;
            public OffsetFormatter(int offset) => _offset = offset;
            public void Serialize(ref FastSerializerWriter writer, in CustomValue value) => writer.WriteUnmanaged(value.Text.Length + _offset);
            public void Deserialize(ref FastSerializerReader reader, ref CustomValue value) => value.Text = new string('x', reader.ReadUnmanaged<int>() - _offset);
        }

        private readonly struct BoxFormatter<T> : IFormatter<Box<T>> where T : unmanaged
        {
            public void Serialize(ref FastSerializerWriter writer, in Box<T> value) { }
            public void Deserialize(ref FastSerializerReader reader, ref Box<T> value) { }
        }

        private readonly struct CustomFormatter : IFormatter<List<ManagedElement>>
        {
            public void Serialize(ref FastSerializerWriter writer, in List<ManagedElement> value) { }
            public void Deserialize(ref FastSerializerReader reader, ref List<ManagedElement> value) { }
        }

        [Test]
        public void ResolvesAndCachesBuiltInFormatters()
        {
            Assert.IsInstanceOf<UnmanagedFormatter<int>>(FormatterProvider.Get<int>());
            Assert.IsInstanceOf<Utf8StringFormatter>(FormatterProvider.Get<string>());
            Assert.IsInstanceOf<FixedListFormatter<FixedString32Bytes, byte>>(FormatterProvider.Get<FixedString32Bytes>());
            Assert.IsInstanceOf<NativeListFormatter<int>>(FormatterProvider.Get<NativeList<int>>());
            Assert.IsInstanceOf<NativeListFormatter<byte>>(FormatterProvider.Get<NativeList<byte>>());
            Assert.IsInstanceOf<ListFormatter<int>>(FormatterProvider.Get<List<int>>());
            Assert.IsInstanceOf<ArrayFormatter<int>>(FormatterProvider.Get<int[]>());
            Assert.IsInstanceOf<NullableFormatter<int>>(FormatterProvider.Get<int?>());
            Assert.IsInstanceOf<DictionaryFormatter<int, byte>>(FormatterProvider.Get<Dictionary<int, byte>>());
            Assert.IsInstanceOf<NativeArrayFormatter<int>>(FormatterProvider.Get<NativeArray<int>>());
            Assert.IsInstanceOf<NativeSliceFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeSlice<int>>());
            Assert.IsInstanceOf<NativeQueueFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeQueue<int>>());
            Assert.IsInstanceOf<NativeReferenceFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeReference<int>>());
            Assert.IsInstanceOf<NativeHashSetFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeHashSet<int>>());
            Assert.IsInstanceOf<NativeParallelHashSetFormatter<int, UnmanagedFormatter<int>>>(FormatterProvider.Get<NativeParallelHashSet<int>>());
            Assert.IsInstanceOf<NativeHashMapFormatter<int, long, UnmanagedFormatter<int>, UnmanagedFormatter<long>>>(FormatterProvider.Get<NativeHashMap<int, long>>());
            Assert.IsInstanceOf<NativeParallelHashMapFormatter<int, long, UnmanagedFormatter<int>, UnmanagedFormatter<long>>>(FormatterProvider.Get<NativeParallelHashMap<int, long>>());
            Assert.IsInstanceOf<NativeBitArrayFormatter>(FormatterProvider.Get<NativeBitArray>());
            Assert.AreSame(FormatterProvider.Get<int>(), FormatterProvider.Get<int>());
        }

        [Test]
        public void RejectsUnsupportedTypes()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<ManagedElement[]>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<ManagedElement?>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Dictionary<int, ManagedElement>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<int[,]>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Array>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<INativeList<byte>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<NativeParallelMultiHashMap<int, int>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<NativeOwner>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<NativeOwner[]>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<List<NativeArray<int>>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<NativeList<NativeList<int>>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<NativeText>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<UnsafeText>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<UnsafeList<int>>());
        }

        [Test]
        public void RegisteringAnElementReplacesCachedBulkFormatters()
        {
            Assert.IsInstanceOf<ListFormatter<Score>>(FormatterProvider.Get<List<Score>>());
            FormatterProvider.Register(new ScoreFormatter());

            List<Score> scores = new() { new Score { Value = 42 } };
            FastSerializerWriter writer = new(stackalloc byte[sizeof(int) + 1]);
            FastSerializer.Serialize(ref writer, scores);
            Assert.AreEqual(5, writer.WrittenCount);

            FastSerializerReader reader = new(writer.WrittenSpan);
            scores.Clear();
            FastSerializer.Deserialize(ref reader, ref scores);
            Assert.AreEqual(42, scores[0].Value);
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void NestedCollectionsUseRegisteredInstancesAfterEarlierMiss()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<List<CustomValue>>());
            FormatterProvider.Register(new OffsetFormatter(10));

            List<CustomValue> items = new() { new CustomValue { Text = "xxx" } };
            FastSerializerWriter writer = new(stackalloc byte[8]);
            FastSerializer.Serialize(ref writer, items);
            FastSerializerReader reader = new(writer.WrittenSpan);
            Assert.AreEqual(1, reader.ReadUnmanaged<int>());
            Assert.AreEqual(13, reader.ReadUnmanaged<int>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void CanRegisterAfterFailedLookup()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<List<ManagedElement>>());
            FormatterProvider.Register(new CustomFormatter());
            Assert.IsInstanceOf<CustomFormatter>(FormatterProvider.Get<List<ManagedElement>>());
        }

        [Test]
        public void GenericRegistrationInvalidatesMissesAndPreservesExactRegistrations()
        {
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Box<int>>());
            IFormatter<Box<long>> exact = new BoxFormatter<long>();
            FormatterProvider.Register(exact);
            FormatterProvider.RegisterGeneric(typeof(Box<>), typeof(BoxFormatter<>));

            Assert.AreSame(exact, FormatterProvider.Get<Box<long>>());
            Assert.IsInstanceOf<BoxFormatter<int>>(FormatterProvider.Get<Box<int>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Box<ManagedElement>>());
            Assert.Throws<FormatterNotRegisteredException>(() => FormatterProvider.Get<Box<string>>());
        }
    }
}
