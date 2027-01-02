using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Tests
{
    public class StreamingTests
    {
        private sealed class WriteOnlyStream : MemoryStream
        {
            public override bool CanSeek => false;
            public override bool CanRead => false;
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override void Flush() => Assert.Fail("Only the caller should flush the stream.");
        }

        private sealed class CallbackStream : MemoryStream
        {
            public Action BeforeWrite { get; set; }

            public override void Write(byte[] buffer, int offset, int count)
            {
                BeforeWrite();
                base.Write(buffer, offset, count);
            }
        }

        [Test]
        public void PreventsReentryThroughoutEnumerationAndWriting()
        {
            using FastSerializer serializer = new();
            using CallbackStream stream = new();
            stream.BeforeWrite = () =>
            {
                Assert.Throws<InvalidOperationException>(() => serializer.Serialize(123));
                Assert.Throws<InvalidOperationException>(() => serializer.Dispose());
            };

            IEnumerable<int> Values()
            {
                Assert.Throws<InvalidOperationException>(() => serializer.Clear());
                yield return 1;
                Assert.Throws<InvalidOperationException>(() => serializer.Write(stream, 2));
                yield return 3;
            }

            serializer.SerializeStream(stream, Values());
            serializer.Write(stream, 4);
            FastSerializerReader reader = new(stream.ToArray());
            Assert.AreEqual(1, reader.ReadUnmanaged<int>());
            Assert.AreEqual(3, reader.ReadUnmanaged<int>());
            Assert.AreEqual(4, reader.ReadUnmanaged<int>());
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void FailedArrayWriteClearsTheCountAndReleasesTheGuard()
        {
            using FastSerializer serializer = new();
            using MemoryStream stream = new(new byte[sizeof(int)]);
            Assert.Throws<NotSupportedException>(() => serializer.SerializeStream(stream, new[] { 7, 8 }));
            CollectionAssert.AreEqual(BitConverter.GetBytes(7), stream.ToArray());
            Assert.IsTrue(serializer.WrittenSpan.IsEmpty);
            serializer.Serialize((byte)9);
            Assert.AreEqual(9, serializer.WrittenSpan[0]);
        }

        [Test]
        public void MixedWritesMatchConsecutiveStaticCalls()
        {
            string[] names = { "first", null, "", new string('é', 8192), "last" };
            GeneratedPoint point = new() { X = 1, Y = 2 };
            FastSerializerWriter writer = new(new byte[32768]);
            FastSerializer.Serialize(ref writer, 42);
            foreach (string name in names)
            {
                FastSerializer.Serialize(ref writer, name);
            }
            FastSerializer.Serialize(ref writer, point);

            using WriteOnlyStream stream = new();
            using (FastSerializer serializer = new(8))
            {
                serializer.Write(stream, 42);
                serializer.SerializeStream(stream, names);
                Assert.AreEqual("last", serializer.Deserialize<string>());
                serializer.Write(stream, point);
            }

            Assert.IsTrue(stream.CanWrite);
            CollectionAssert.AreEqual(writer.WrittenSpan.ToArray(), stream.ToArray());
        }

        [Test]
        public void NativeListUsesTheSameLayoutAsIndividualWrites()
        {
            using NativeList<int> values = new(Allocator.Temp);
            values.Add(42);
            values.Add(-123);
            using FastSerializer serializer = new();
            using MemoryStream stream = new();
            serializer.SerializeStream(stream, values);
            FastSerializerReader reader = new(stream.ToArray());
            Assert.AreEqual(42, reader.ReadUnmanaged<int>());
            Assert.AreEqual(-123, reader.ReadUnmanaged<int>());
            Assert.AreEqual(0, reader.Remaining);
            Assert.AreEqual(2, values.Length);
        }

        [Test]
        public void WritesEachValueBeforeAdvancingTheEnumerator()
        {
            using FastSerializer serializer = new(16);
            using MemoryStream stream = new();
            const int Count = 10000;

            IEnumerable<int> Values()
            {
                for (int i = 0; i < Count; i++)
                {
                    yield return i;
                    if (stream.Length != (i + 1) * sizeof(int))
                    {
                        Assert.Fail($"Missing data after item {i}.");
                    }
                }
            }

            serializer.SerializeStream(stream, Values());
            Assert.Less(serializer.Capacity, stream.Length);
            FastSerializerReader reader = new(stream.ToArray());
            for (int i = 0; i < Count; i++)
            {
                Assert.AreEqual(i, reader.ReadUnmanaged<int>());
            }
            Assert.AreEqual(0, reader.Remaining);
        }

        [Test]
        public void EmptySequenceLeavesStreamAtCurrentPosition()
        {
            using FastSerializer serializer = new();
            using MemoryStream stream = new();
            stream.WriteByte(1);
            serializer.SerializeStream(stream, Array.Empty<int>());
            Assert.AreEqual(1, stream.Position);
            Assert.AreEqual(0, serializer.Capacity);
        }

        [Test]
        public void EnumerationAndWriteErrorsPropagateAndSerializerRemainsUsable()
        {
            using FastSerializer serializer = new();
            using MemoryStream stream = new(new byte[sizeof(int)]);

            static IEnumerable<int> Values()
            {
                yield return 123;
                throw new InvalidOperationException();
            }

            Assert.Throws<InvalidOperationException>(() => serializer.SerializeStream(stream, Values()));
            CollectionAssert.AreEqual(BitConverter.GetBytes(123), stream.ToArray());
            CollectionAssert.AreEqual(BitConverter.GetBytes(123), serializer.WrittenSpan.ToArray());
            Assert.Throws<NotSupportedException>(() => serializer.Write(stream, 456));
            stream.Position = 0;
            serializer.Write(stream, 789);
            CollectionAssert.AreEqual(BitConverter.GetBytes(789), stream.ToArray());
        }

        [Test]
        public void RejectsInvalidArgumentsAndDisposedSerializer()
        {
            using FastSerializer serializer = new();
            using MemoryStream readOnly = new(Array.Empty<byte>(), writable: false);
            Assert.Throws<ArgumentNullException>(() => serializer.Write(null, 1));
            Assert.Throws<ArgumentNullException>(() => serializer.SerializeStream<int>(Stream.Null, null));
            Assert.Throws<ArgumentException>(() => serializer.SerializeStream(readOnly, Array.Empty<int>()));
            serializer.Dispose();
            Assert.Throws<ObjectDisposedException>(() => serializer.Write(Stream.Null, 1));
            Assert.Throws<ObjectDisposedException>(() => serializer.SerializeStream(Stream.Null, Array.Empty<int>()));
        }
    }
}
