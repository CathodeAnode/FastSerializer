using System.Runtime.CompilerServices;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Serializes values using the managed formatter registry.</summary>
    /// <remarks>In Burst jobs, call the generated type or concrete formatter directly.</remarks>
    public static class FastSerializer
    {
        /// <summary>Writes one value and advances the caller's writer.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Serialize<T>(ref FastSerializerWriter writer, in T value)
        {
            FormatterProvider.Get<T>().Serialize(ref writer, in value);
        }

        /// <summary>Reads one value and advances the caller's reader, reusing the destination when possible.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Deserialize<T>(ref FastSerializerReader reader, ref T? value)
        {
            FormatterProvider.Get<T?>().Deserialize(ref reader, ref value);
        }
    }
}
