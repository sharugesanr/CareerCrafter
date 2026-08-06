using System;

namespace CareerCrafter.Core.Exceptions
{
    /// <summary>
    /// Thrown when a call to an external AI provider (the LLM provider, the embeddings
    /// provider) fails — timeout, rate limit, malformed response, or any other upstream
    /// failure. Caught by ExceptionMiddleware and mapped to 502 Bad Gateway, per the Phase 1
    /// error-handling convention (see docs/api-conventions.md).
    /// </summary>
    public class AIServiceException : Exception
    {
        public AIServiceException(string message) : base(message) { }

        public AIServiceException(string message, Exception innerException) : base(message, innerException) { }
    }
}
