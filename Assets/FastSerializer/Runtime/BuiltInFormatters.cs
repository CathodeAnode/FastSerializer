using System;
using System.Collections.Generic;
using CathodeAnode.FastSerializer;
using CathodeAnode.FastSerializer.Formatters;
using Unity.Collections;

// The managed provider and the source generator read these same registrations.
// The optional third type handles collections whose elements can all be copied verbatim.
[assembly: BuiltInFormatter(typeof(string), typeof(StringFormatter))]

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
