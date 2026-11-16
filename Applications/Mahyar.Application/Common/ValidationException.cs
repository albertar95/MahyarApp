using System;

namespace Mahyar.Application.Common
{
    /// <summary>Input rejected by the Application layer. Mapped to 400 Bad Request (ADR-003).</summary>
    public sealed class ValidationException : ArgumentException
    {
        public ValidationException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
