using System;

namespace Mahyar.Application.Common
{
    /// <summary>The request conflicts with the current state. Mapped to 409 Conflict (ADR-003).</summary>
    public sealed class ConflictException : InvalidOperationException
    {
        public ConflictException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
