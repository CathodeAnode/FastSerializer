using Unity.Collections;

namespace CathodeAnode.FastSerializer.Formatters
{
    [GenerateTestsForBurstCompatibility]
    public readonly struct UnmanagedFormatter<T> : IFormatter<T>
        where T : unmanaged
    {
        public void Serialize(ref Writer writer, in T value)
        {
            writer.WriteUnmanaged(value);
        }

        public void Deserialize(ref Reader reader, ref T value)
        {
            value = reader.ReadUnmanaged<T>();
        }
    }
}
