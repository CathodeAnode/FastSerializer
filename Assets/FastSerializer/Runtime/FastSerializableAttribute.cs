using System;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Marks a partial struct or class for compile-time serializer generation.</summary>
    [AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false)]
    public sealed class FastSerializableAttribute : Attribute
    {
    }
}
