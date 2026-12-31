namespace CathodeAnode.FastSerializer
{
    /// <summary>Defines how to write and read one value in a sequence.</summary>
    public interface IFormatter<T>
    {
        /// <summary>Writes the value and advances the caller's writer.</summary>
        public void Serialize(ref FastSerializerWriter writer, in T value);

        /// <summary>Reads a value, reusing the destination when possible.</summary>
        public void Deserialize(ref FastSerializerReader reader, ref T value);
    }
}
