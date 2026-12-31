using System.Runtime.CompilerServices;
using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility(GenericTypeArguments = new[] { typeof(int) })]
    public readonly struct UnmanagedFormatter<T> : IFormatter<T>
        where T : unmanaged
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Serialize(ref FastSerializerWriter writer, in T value)
        {
            writer.WriteUnmanaged(in value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Deserialize(ref FastSerializerReader reader, ref T value)
        {
            value = reader.ReadUnmanaged<T>();
        }
    }
}
