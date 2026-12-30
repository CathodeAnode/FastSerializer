using System;

namespace CathodeAnode.FastSerializer
{
    /// <summary>Marks a partial struct or class for compile-time serializer generation.</summary>
    [AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false)]
    public sealed class FastSerializableAttribute : Attribute
    {
        /// <summary>When <see langword="true"/>, eligible unmanaged structs are copied in one shot instead of member by member.</summary>
        public bool AllowBlit { get; set; } = true;
    }
}
