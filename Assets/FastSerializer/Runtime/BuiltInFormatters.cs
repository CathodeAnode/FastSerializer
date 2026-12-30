using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;
using Unity.Collections;

// The managed provider and the source generator read these same registrations.
// The optional third type handles collections whose elements can all be copied verbatim.
[assembly: BuiltInFormatter(typeof(string), typeof(Utf8StringFormatter))]
[assembly: BuiltInFormatter(typeof(Nullable<>), typeof(NullableFormatter<,>), typeof(NullableFormatter<>))]
[assembly: BuiltInFormatter(typeof(Array), typeof(ArrayFormatter<,>), typeof(ArrayFormatter<>))]
[assembly: BuiltInFormatter(typeof(ArraySegment<>), typeof(ArraySegmentFormatter<,>))]
[assembly: BuiltInFormatter(typeof(Memory<>), typeof(MemoryFormatter<,>))]
[assembly: BuiltInFormatter(typeof(ReadOnlyMemory<>), typeof(ReadOnlyMemoryFormatter<,>))]

[assembly: BuiltInFormatter(typeof(List<>), typeof(ListFormatter<,>), typeof(ListFormatter<>))]
[assembly: BuiltInFormatter(typeof(Dictionary<,>), typeof(DictionaryFormatter<,,,>), typeof(DictionaryFormatter<,>))]
[assembly: BuiltInFormatter(typeof(HashSet<>), typeof(HashSetFormatter<,>))]
[assembly: BuiltInFormatter(typeof(SortedSet<>), typeof(SortedSetFormatter<,>))]
[assembly: BuiltInFormatter(typeof(SortedDictionary<,>), typeof(SortedDictionaryFormatter<,,,>))]
[assembly: BuiltInFormatter(typeof(LinkedList<>), typeof(LinkedListFormatter<,>))]
[assembly: BuiltInFormatter(typeof(Queue<>), typeof(QueueFormatter<,>))]
[assembly: BuiltInFormatter(typeof(Stack<>), typeof(StackFormatter<,>))]

// Inline Unity lists and strings share the same element contract regardless of capacity.
[assembly: BuiltInFormatter(typeof(INativeList<>), typeof(FixedListFormatter<,,>), typeof(FixedListFormatter<,>))]
[assembly: BuiltInFormatter(typeof(NativeArray<>), typeof(NativeArrayFormatter<,>), typeof(NativeArrayFormatter<>))]
[assembly: BuiltInFormatter(typeof(NativeList<>), typeof(NativeListFormatter<,>), typeof(NativeListFormatter<>))]
[assembly: BuiltInFormatter(typeof(NativeSlice<>), typeof(NativeSliceFormatter<,>))]
[assembly: BuiltInFormatter(typeof(NativeReference<>), typeof(NativeReferenceFormatter<,>))]
[assembly: BuiltInFormatter(typeof(NativeBitArray), typeof(NativeBitArrayFormatter))]
[assembly: BuiltInFormatter(typeof(NativeQueue<>), typeof(NativeQueueFormatter<,>))]
[assembly: BuiltInFormatter(typeof(NativeHashMap<,>), typeof(NativeHashMapFormatter<,,,>))]
[assembly: BuiltInFormatter(typeof(NativeHashSet<>), typeof(NativeHashSetFormatter<,>))]
[assembly: BuiltInFormatter(typeof(NativeParallelHashMap<,>), typeof(NativeParallelHashMapFormatter<,,,>))]
[assembly: BuiltInFormatter(typeof(NativeParallelHashSet<>), typeof(NativeParallelHashSetFormatter<,>))]

namespace CathodeAnode.FastSerializer
{
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    internal sealed class BuiltInFormatterAttribute : Attribute
    {
        public Type Target { get; }
        public Type Formatter { get; }
        public Type? BulkFormatter { get; }

        public BuiltInFormatterAttribute(Type target, Type formatter, Type? bulkFormatter = null)
        {
            Target = target;
            Formatter = formatter;
            BulkFormatter = bulkFormatter;
        }
    }
}
