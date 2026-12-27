using System;

namespace CathodeAnode.FastSerializer
{
    public class FastSerializerException : Exception
    {
        public FastSerializerException() { }

        public FastSerializerException(string? message)
            : base(message) { }

        public FastSerializerException(string? message, Exception? innerException)
            : base(message, innerException) { }
    }
}
