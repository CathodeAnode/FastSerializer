using System;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Selects a specific struct <see cref="IFormatter{T}"/> for a member of a <see cref="FastSerializableAttribute"/> type.</summary>
    /// <remarks>The formatter type must be a concrete struct implementing <see cref="IFormatter{T}"/> for the exact member type.</remarks>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = false, AllowMultiple = false)]
    public sealed class FastFormatterAttribute : Attribute
    {
        public Type FormatterType { get; }

        public FastFormatterAttribute(Type formatterType)
        {
            FormatterType = formatterType;
        }
    }
}
