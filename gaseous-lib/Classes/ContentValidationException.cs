using System;

namespace gaseous_server.Classes.Content
{
    /// <summary>
    /// Exception for user-submitted content that failed validation.
    /// The message is authored by the library (static, user-facing text such as
    /// "Invalid image data.") and is safe to surface to API clients. Arbitrary
    /// internal exceptions (paths, SQL fragments) must never be returned to
    /// clients — log them and return a generic message instead.
    /// </summary>
    public class ContentValidationException : InvalidOperationException
    {
        public ContentValidationException(string message) : base(message)
        {
        }

        public ContentValidationException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}