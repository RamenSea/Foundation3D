using System;

namespace RamenSea.Foundation.General
{
    public class BaseFoundationException : Exception
    {
        public BaseFoundationException() { }
        public BaseFoundationException(string message) : base(message) { }
        public BaseFoundationException(string message, Exception innerException) : base(message, innerException) { }
    }
}
