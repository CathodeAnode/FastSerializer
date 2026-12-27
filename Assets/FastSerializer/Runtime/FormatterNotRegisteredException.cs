using System;

namespace CathodeAnode.FastSerializer
{
    public class FormatterNotRegisteredException : FastSerializerException
    {
        public FormatterNotRegisteredException(string? message)
            : base(message) { }

        public FormatterNotRegisteredException(string? message, Exception? innerException)
            : base(message, innerException) { }
    }
}
