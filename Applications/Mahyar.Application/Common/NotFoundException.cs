using System;

namespace Mahyar.Application.Common
{
    /// <summary>A requested resource does not exist. Mapped to 404 Not Found (ADR-003).</summary>
    public sealed class NotFoundException : Exception
    {
        public NotFoundException(string code, string message)
            : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
