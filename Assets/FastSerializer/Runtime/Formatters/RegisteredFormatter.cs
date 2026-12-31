namespace CathodeAnode.FastSerializer.Formatters
{
    // A registered formatter may be a class or hold state. Resolve that instance at use time.
    internal readonly struct RegisteredFormatter<T> : IFormatter<T>
    {
        public void Serialize(ref FastSerializerWriter writer, in T value) =>
            FormatterProvider.Get<T>().Serialize(ref writer, in value);

        public void Deserialize(ref FastSerializerReader reader, ref T value) =>
            FormatterProvider.Get<T>().Deserialize(ref reader, ref value);
    }
}
