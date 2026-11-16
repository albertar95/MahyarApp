using System;

namespace Mahyar.Application.Common
{
    /// <summary>A login was refused (ADR-002 point 8). Mapped to ProblemDetails by the API (ADR-002 point 8, ADR-003).</summary>
    public sealed class AuthenticationFailedException : Exception
    {
        public AuthenticationFailedException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
