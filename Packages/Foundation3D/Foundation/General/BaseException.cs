using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Serialization;

namespace RamenSea.Foundation.General {
    public class BaseFoundationException: Exception {
        public BaseFoundationException() { }
#pragma warning disable SYSLIB0051
        protected BaseFoundationException([NotNull] SerializationInfo info, StreamingContext context) : base(info, context) { }
#pragma warning restore SYSLIB0051
        public BaseFoundationException(string message) : base(message) { }
        public BaseFoundationException(string message, Exception innerException) : base(message, innerException) { }
    }
}